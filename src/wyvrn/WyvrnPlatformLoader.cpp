//! Platform loader for the Razer Chromatic library that exports the WYVRN SDK.
//!
//! Windows behaviour follows `UnicodeWyvrnAPI::InitAPI()` from the WYVRN C++ SDK:
//!   1. Look for RzChromatic64.dll (RzChromatic.dll on 32-bit) in the system folder.
//!   2. Require file version 2.0.2.0 or newer.
//!   3. Require a valid Authenticode signature issued to "Razer USA Ltd."
//!      (define NO_CHECK_WYVRNSDK_LIBRARY_SIGNATURE to skip, e.g. for emulators).
//!   4. Resolve PluginCoreInitSDK, PluginCoreSetEventName and PluginCoreUnInit.
//! Other platforms return RZRESULT_DLL_NOT_FOUND so games still run, without effects.

#include "WyvrnAPI.h"
#include "WyvrnErrors.h"

#ifdef _WIN32

#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#include <windows.h>
#include <softpub.h>
#include <wincrypt.h>
#include <wintrust.h>

#include <cstdio>
#include <string>
#include <vector>

#ifdef _MSC_VER
#pragma comment(lib, "wintrust")
#pragma comment(lib, "crypt32")
#pragma comment(lib, "version")
#endif

#ifdef _WIN64
#define RAZER_CHROMATIC_DLL L"RzChromatic64.dll"
#else
#define RAZER_CHROMATIC_DLL L"RzChromatic.dll"
#endif

namespace
{
	HMODULE sLibrary = nullptr;

	std::wstring GetLibraryPath()
	{
		// Only load from the system directory to avoid DLL search-order hijacking.
		wchar_t systemDir[MAX_PATH] = {};
		const UINT length = GetSystemDirectoryW(systemDir, MAX_PATH);
		if (length == 0 || length >= MAX_PATH)
		{
			return RAZER_CHROMATIC_DLL;
		}
		std::wstring path = systemDir;
		if (!path.empty() && path.back() != L'\\')
		{
			path += L"\\";
		}
		path += RAZER_CHROMATIC_DLL;
		return path;
	}

	bool GetFileVersion(const std::wstring& path, WyvrnSDK::LibraryVersion& version)
	{
		DWORD handle = 0;
		const DWORD size = GetFileVersionInfoSizeW(path.c_str(), &handle);
		if (size == 0)
		{
			return false;
		}
		std::vector<unsigned char> data(size);
		if (!GetFileVersionInfoW(path.c_str(), handle, size, data.data()))
		{
			return false;
		}
		VS_FIXEDFILEINFO* info = nullptr;
		UINT infoSize = 0;
		if (!VerQueryValueW(data.data(), L"\\", reinterpret_cast<LPVOID*>(&info), &infoSize) || infoSize == 0 || info == nullptr)
		{
			return false;
		}
		if (info->dwSignature != 0xfeef04bd)
		{
			return false;
		}
		version.Major = (info->dwFileVersionMS >> 16) & 0xffff;
		version.Minor = (info->dwFileVersionMS >> 0) & 0xffff;
		version.Revision = (info->dwFileVersionLS >> 16) & 0xffff;
		version.Build = (info->dwFileVersionLS >> 0) & 0xffff;
		return true;
	}

#ifndef NO_CHECK_WYVRNSDK_LIBRARY_SIGNATURE
	bool IsSignedByRazer(const std::wstring& path)
	{
		bool result = false;
		HCERTSTORE store = nullptr;
		HCRYPTMSG message = nullptr;
		DWORD encoding = 0;
		DWORD contentType = 0;
		DWORD formatType = 0;
		std::vector<unsigned char> signerBuffer;
		PCCERT_CONTEXT certificate = nullptr;

		if (CryptQueryObject(CERT_QUERY_OBJECT_FILE, path.c_str(),
			CERT_QUERY_CONTENT_FLAG_PKCS7_SIGNED_EMBED, CERT_QUERY_FORMAT_FLAG_BINARY, 0,
			&encoding, &contentType, &formatType, &store, &message, nullptr))
		{
			DWORD signerSize = 0;
			if (CryptMsgGetParam(message, CMSG_SIGNER_INFO_PARAM, 0, nullptr, &signerSize) && signerSize > 0)
			{
				signerBuffer.resize(signerSize);
				PCMSG_SIGNER_INFO signer = reinterpret_cast<PCMSG_SIGNER_INFO>(signerBuffer.data());
				if (CryptMsgGetParam(message, CMSG_SIGNER_INFO_PARAM, 0, signer, &signerSize))
				{
					CERT_INFO certInfo = {};
					certInfo.Issuer = signer->Issuer;
					certInfo.SerialNumber = signer->SerialNumber;
					certificate = CertFindCertificateInStore(store, X509_ASN_ENCODING | PKCS_7_ASN_ENCODING,
						0, CERT_FIND_SUBJECT_CERT, &certInfo, nullptr);
					if (certificate != nullptr)
					{
						const DWORD nameSize = CertGetNameStringW(certificate, CERT_NAME_SIMPLE_DISPLAY_TYPE, 0, nullptr, nullptr, 0);
						if (nameSize > 1)
						{
							std::vector<wchar_t> name(nameSize);
							if (CertGetNameStringW(certificate, CERT_NAME_SIMPLE_DISPLAY_TYPE, 0, nullptr, name.data(), nameSize) > 1)
							{
								result = _wcsicmp(name.data(), L"Razer USA Ltd.") == 0;
							}
						}
					}
				}
			}
		}

		if (certificate != nullptr) CertFreeCertificateContext(certificate);
		if (store != nullptr) CertCloseStore(store, 0);
		if (message != nullptr) CryptMsgClose(message);
		return result;
	}

	bool IsTrustedRazerModule(const std::wstring& path)
	{
		WINTRUST_FILE_INFO fileData = {};
		fileData.cbStruct = sizeof(WINTRUST_FILE_INFO);
		fileData.pcwszFilePath = path.c_str();

		GUID policy = WINTRUST_ACTION_GENERIC_VERIFY_V2;
		WINTRUST_DATA trustData = {};
		trustData.cbStruct = sizeof(trustData);
		trustData.dwUIChoice = WTD_UI_NONE;
		trustData.fdwRevocationChecks = WTD_REVOKE_NONE;
		trustData.dwUnionChoice = WTD_CHOICE_FILE;
		trustData.dwStateAction = WTD_STATEACTION_VERIFY;
		trustData.pFile = &fileData;

		const LONG status = WinVerifyTrust(nullptr, &policy, &trustData);
		const bool result = status == ERROR_SUCCESS && IsSignedByRazer(path);

		trustData.dwStateAction = WTD_STATEACTION_CLOSE;
		WinVerifyTrust(nullptr, &policy, &trustData);
		return result;
	}
#endif

	RZRESULT LoadChromatic(WyvrnSDK::WyvrnFunctions& functions)
	{
		const std::wstring path = GetLibraryPath();

		WyvrnSDK::LibraryVersion version;
		if (GetFileAttributesW(path.c_str()) == INVALID_FILE_ATTRIBUTES)
		{
			return RZRESULT_DLL_NOT_FOUND;
		}
		if (!GetFileVersion(path, version) || !WyvrnSDK::IsVersionSameOrNewer(version, WyvrnSDK::MIN_LIBRARY_VERSION))
		{
			fprintf(stderr, "WyvrnSDK: Detected old version of the Chromatic library!\n");
			return RZRESULT_DLL_NOT_FOUND;
		}

#ifndef NO_CHECK_WYVRNSDK_LIBRARY_SIGNATURE
		if (!IsTrustedRazerModule(path))
		{
			fprintf(stderr, "WyvrnSDK: Chromatic library has an invalid signature!\n");
			return RZRESULT_DLL_INVALID_SIGNATURE;
		}
#endif

		HMODULE library = LoadLibraryW(path.c_str());
		if (library == nullptr)
		{
			fprintf(stderr, "WyvrnSDK: Failed to load the Chromatic library!\n");
			return RZRESULT_DLL_NOT_FOUND;
		}
		sLibrary = library;

		functions.CoreInitSDK = reinterpret_cast<WyvrnSDK::PLUGIN_CORE_INIT_SDK>(GetProcAddress(library, "PluginCoreInitSDK"));
		functions.CoreSetEventName = reinterpret_cast<WyvrnSDK::PLUGIN_CORE_SET_EVENT_NAME>(GetProcAddress(library, "PluginCoreSetEventName"));
		functions.CoreUnInit = reinterpret_cast<WyvrnSDK::PLUGIN_CORE_UNINIT>(GetProcAddress(library, "PluginCoreUnInit"));
		if (!functions.IsComplete())
		{
			fprintf(stderr, "WyvrnSDK: The Chromatic library is missing WYVRN exports!\n");
		}
		return RZRESULT_SUCCESS;
	}

	void UnloadChromatic()
	{
		if (sLibrary != nullptr)
		{
			FreeLibrary(sLibrary);
			sLibrary = nullptr;
		}
	}
}

namespace WyvrnSDK
{
	WyvrnLoader WyvrnAPI::PlatformLoader()
	{
		return WyvrnLoader{ LoadChromatic, UnloadChromatic };
	}
}

#else // !_WIN32

namespace WyvrnSDK
{
	WyvrnLoader WyvrnAPI::PlatformLoader()
	{
		// The WYVRN SDK requires Razer Synapse on Windows.
		return WyvrnLoader{
			[](WyvrnFunctions&) -> RZRESULT { return RZRESULT_DLL_NOT_FOUND; },
			[]() {}
		};
	}
}

#endif
