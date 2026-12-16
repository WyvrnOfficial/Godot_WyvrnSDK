//! \file WyvrnAPI.h
//! \brief Engine-agnostic port of the WYVRN C++ SDK wrapper (`WyvrnSDK::WyvrnAPI`).
//!
//! The WYVRN SDK is three functions exported by the Razer Chromatic library
//! (`RzChromatic64.dll` / `RzChromatic.dll`, installed with Razer Synapse):
//!
//!   RZRESULT PluginCoreInitSDK(APPINFOTYPE* AppInfo);
//!   RZRESULT PluginCoreSetEventName(const wchar_t* Name);
//!   RZRESULT PluginCoreUnInit();
//!
//! This class reproduces the state machine of the reference wrappers
//! (C++ `WyvrnAPI`, Unity `WyvrnAPI`, Unreal `UWyvrnSDKPluginBPLibrary`)
//! while letting tests inject a fake library through `Loader`.

#pragma once

#include "WyvrnSDKTypes.h"

#include <functional>
#include <string>

namespace WyvrnSDK
{
	typedef RZRESULT (*PLUGIN_CORE_INIT_SDK)(APPINFOTYPE* AppInfo);
	//! `const wchar_t*` in the native library. Identical ABI on Windows.
	typedef RZRESULT (*PLUGIN_CORE_SET_EVENT_NAME)(const char16_t* Name);
	typedef RZRESULT (*PLUGIN_CORE_UNINIT)();

	//! Exported function table resolved from the native library.
	struct WyvrnFunctions
	{
		PLUGIN_CORE_INIT_SDK CoreInitSDK = nullptr;
		PLUGIN_CORE_SET_EVENT_NAME CoreSetEventName = nullptr;
		PLUGIN_CORE_UNINIT CoreUnInit = nullptr;

		bool IsComplete() const
		{
			return CoreInitSDK != nullptr && CoreSetEventName != nullptr && CoreUnInit != nullptr;
		}
	};

	//! How the native library is loaded and released.
	//! `Load` fills the function table and returns RZRESULT_SUCCESS, or returns an
	//! error such as RZRESULT_DLL_NOT_FOUND / RZRESULT_DLL_INVALID_SIGNATURE.
	struct WyvrnLoader
	{
		std::function<RZRESULT(WyvrnFunctions&)> Load;
		std::function<void()> Unload;
	};

	//! Minimum version of the Chromatic library that exposes the WYVRN exports.
	//! Matches `IsFileVersionSameOrNewer(path, 2, 0, 2, 0)` in the C++ SDK.
	struct LibraryVersion
	{
		int Major = 0;
		int Minor = 0;
		int Revision = 0;
		int Build = 0;
	};
	constexpr LibraryVersion MIN_LIBRARY_VERSION = { 2, 0, 2, 0 };

	//! True if `actual` >= `minimum`, comparing each part in order.
	bool IsVersionSameOrNewer(const LibraryVersion& actual, const LibraryVersion& minimum);

	//! Copy a UTF-16 string into a fixed buffer, truncating and always null-terminating.
	void CopyString(char16_t* destination, size_t capacity, const std::u16string& source);

	//! Build an APPINFOTYPE from UTF-16 strings (SupportedDevice is always 63).
	APPINFOTYPE MakeAppInfo(
		const std::u16string& title,
		const std::u16string& description,
		const std::u16string& authorName,
		const std::u16string& authorContact,
		uint32_t category);

	class WyvrnAPI
	{
	public:
		//! Uses the platform loader (Windows: RzChromatic DLL from the system folder,
		//! version and Razer signature checked; other platforms: RZRESULT_DLL_NOT_FOUND).
		WyvrnAPI();
		explicit WyvrnAPI(WyvrnLoader loader);
		~WyvrnAPI();

		WyvrnAPI(const WyvrnAPI&) = delete;
		WyvrnAPI& operator=(const WyvrnAPI&) = delete;

		//! Process-wide instance used by the engine bindings.
		static WyvrnAPI& Instance();

		//! The loader used by the default constructor.
		static WyvrnLoader PlatformLoader();

		//! Load the native library. Called lazily by CoreInitSDK.
		RZRESULT InitAPI();
		//! Release the native library (does not call CoreUnInit).
		RZRESULT UninitAPI();
		//! True once the native library is loaded and all exports were found.
		bool GetIsInitializedAPI() const;
		//! True after CoreInitSDK succeeded and before CoreUnInit succeeded.
		bool IsInitialized() const;

		//! Initialize the SDK. Loads the library if needed. Returns RZRESULT_SUCCESS
		//! immediately if already initialized.
		RZRESULT CoreInitSDK(APPINFOTYPE* appInfo);
		//! Send a named game event. Returns RZRESULT_INVALID (-1) before init.
		RZRESULT CoreSetEventName(const char16_t* name);
		//! Uninitialize the SDK. Returns RZRESULT_SUCCESS if not initialized.
		RZRESULT CoreUnInit();

		//! CoreUnInit followed by UninitAPI. Used on engine shutdown.
		void Shutdown();

		//! Replace the loader. Shuts down the current library first.
		//! Used by tests to inject a fake library.
		void SetLoader(WyvrnLoader loader);

		//! Last result returned by the native library or the loader.
		RZRESULT GetLastResult() const { return _lastResult; }

	private:
		WyvrnLoader _loader;
		WyvrnFunctions _functions;
		bool _isInitializedAPI = false;
		bool _initialized = false;
		bool _invalidSignature = false;
		RZRESULT _lastResult = 0;
	};
}
