#include "WyvrnAPI.h"
#include "WyvrnErrors.h"

#include <cstring>
#include <utility>

namespace WyvrnSDK
{
	bool IsVersionSameOrNewer(const LibraryVersion& actual, const LibraryVersion& minimum)
	{
		if (actual.Major != minimum.Major)
		{
			return actual.Major > minimum.Major;
		}
		if (actual.Minor != minimum.Minor)
		{
			return actual.Minor > minimum.Minor;
		}
		if (actual.Revision != minimum.Revision)
		{
			return actual.Revision > minimum.Revision;
		}
		return actual.Build >= minimum.Build;
	}

	void CopyString(char16_t* destination, size_t capacity, const std::u16string& source)
	{
		if (destination == nullptr || capacity == 0)
		{
			return;
		}
		const size_t count = source.size() < capacity - 1 ? source.size() : capacity - 1;
		if (count > 0)
		{
			std::memcpy(destination, source.data(), count * sizeof(char16_t));
		}
		destination[count] = u'\0';
	}

	APPINFOTYPE MakeAppInfo(
		const std::u16string& title,
		const std::u16string& description,
		const std::u16string& authorName,
		const std::u16string& authorContact,
		uint32_t category)
	{
		APPINFOTYPE appInfo = {};
		CopyString(appInfo.Title, APPINFO_TITLE_LENGTH, title);
		CopyString(appInfo.Description, APPINFO_DESCRIPTION_LENGTH, description);
		CopyString(appInfo.Author.Name, APPINFO_AUTHOR_NAME_LENGTH, authorName);
		CopyString(appInfo.Author.Contact, APPINFO_AUTHOR_CONTACT_LENGTH, authorContact);
		appInfo.SupportedDevice = SUPPORTED_DEVICE_ALL;
		appInfo.Category = category;
		return appInfo;
	}

	WyvrnAPI::WyvrnAPI()
		: WyvrnAPI(PlatformLoader())
	{
	}

	WyvrnAPI::WyvrnAPI(WyvrnLoader loader)
		: _loader(std::move(loader))
	{
	}

	WyvrnAPI::~WyvrnAPI()
	{
		// Release the library handle, but do not call into it: during static
		// destruction the library may already be gone. Engines call Shutdown().
		UninitAPI();
	}

	WyvrnAPI& WyvrnAPI::Instance()
	{
		static WyvrnAPI instance;
		return instance;
	}

	RZRESULT WyvrnAPI::InitAPI()
	{
		// Abort if a previous load found an invalid signature.
		if (_invalidSignature)
		{
			_lastResult = RZRESULT_DLL_INVALID_SIGNATURE;
			return _lastResult;
		}
		if (_isInitializedAPI)
		{
			return RZRESULT_SUCCESS;
		}
		if (!_loader.Load)
		{
			_lastResult = RZRESULT_DLL_NOT_FOUND;
			return _lastResult;
		}

		WyvrnFunctions functions;
		RZRESULT result = _loader.Load(functions);
		if (result == RZRESULT_DLL_INVALID_SIGNATURE)
		{
			_invalidSignature = true;
		}
		if (result != RZRESULT_SUCCESS)
		{
			_lastResult = result;
			return result;
		}
		if (!functions.IsComplete())
		{
			// Same as the reference wrapper: a missing export fails with -1.
			if (_loader.Unload)
			{
				_loader.Unload();
			}
			_lastResult = RZRESULT_INVALID;
			return _lastResult;
		}

		_functions = functions;
		_isInitializedAPI = true;
		_lastResult = RZRESULT_SUCCESS;
		return RZRESULT_SUCCESS;
	}

	RZRESULT WyvrnAPI::UninitAPI()
	{
		if (!_isInitializedAPI)
		{
			return RZRESULT_SUCCESS;
		}
		if (_loader.Unload)
		{
			_loader.Unload();
		}
		_functions = WyvrnFunctions();
		_isInitializedAPI = false;
		_initialized = false;
		return RZRESULT_SUCCESS;
	}

	bool WyvrnAPI::GetIsInitializedAPI() const
	{
		return _isInitializedAPI;
	}

	bool WyvrnAPI::IsInitialized() const
	{
		return _isInitializedAPI && _initialized;
	}

	RZRESULT WyvrnAPI::CoreInitSDK(APPINFOTYPE* appInfo)
	{
		if (appInfo == nullptr)
		{
			_lastResult = RZRESULT_INVALID_PARAMETER;
			return _lastResult;
		}
		if (!_isInitializedAPI)
		{
			RZRESULT result = InitAPI();
			if (result != RZRESULT_SUCCESS)
			{
				return result;
			}
		}
		if (_initialized)
		{
			return RZRESULT_SUCCESS;
		}

		// Matches the C++ (`const DWORD SupportedDevice = 63`) and Unity SDKs.
		appInfo->SupportedDevice = SUPPORTED_DEVICE_ALL;

		RZRESULT result = _functions.CoreInitSDK(appInfo);
		if (result == RZRESULT_SUCCESS)
		{
			_initialized = true;
		}
		_lastResult = result;
		return result;
	}

	RZRESULT WyvrnAPI::CoreSetEventName(const char16_t* name)
	{
		if (!_isInitializedAPI || !_initialized)
		{
			return RZRESULT_INVALID;
		}
		if (name == nullptr)
		{
			_lastResult = RZRESULT_INVALID_PARAMETER;
			return _lastResult;
		}
		RZRESULT result = _functions.CoreSetEventName(name);
		_lastResult = result;
		return result;
	}

	RZRESULT WyvrnAPI::CoreUnInit()
	{
		if (!_isInitializedAPI || !_initialized)
		{
			return RZRESULT_SUCCESS;
		}
		RZRESULT result = _functions.CoreUnInit();
		if (result == RZRESULT_SUCCESS)
		{
			_initialized = false;
		}
		_lastResult = result;
		return result;
	}

	void WyvrnAPI::SetLoader(WyvrnLoader loader)
	{
		Shutdown();
		_loader = std::move(loader);
		_invalidSignature = false;
		_lastResult = RZRESULT_SUCCESS;
	}

	void WyvrnAPI::Shutdown()
	{
		CoreUnInit();
		UninitAPI();
	}
}
