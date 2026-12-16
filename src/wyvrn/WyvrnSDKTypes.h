//! \file WyvrnSDKTypes.h
//! \brief Engine-agnostic data types for the WYVRN SDK.
//!
//! Mirrors `Razer/WyvrnSDKTypes.h` from the WYVRN C++ SDK
//! (https://github.com/WyvrnOfficial/CSDK_WyvrnSDK_GameSample) but uses
//! fixed-width types so the core can be compiled and unit tested on any
//! platform. On Windows `char16_t` and `wchar_t` are both 2-byte UTF-16 code
//! units, so the struct layout is identical to the one `RzChromatic64.dll`
//! expects.

#pragma once

#include <cstddef>
#include <cstdint>

//! Return result (`LONG` on Windows, always 32 bits).
typedef int32_t RZRESULT;

namespace WyvrnSDK
{
	constexpr size_t APPINFO_TITLE_LENGTH = 256;
	constexpr size_t APPINFO_DESCRIPTION_LENGTH = 1024;
	constexpr size_t APPINFO_AUTHOR_NAME_LENGTH = 256;
	constexpr size_t APPINFO_AUTHOR_CONTACT_LENGTH = 256;

	//! All Chroma device types:
	//! 0x01 Keyboards | 0x02 Mice | 0x04 Headset | 0x08 Mousepads | 0x10 Keypads | 0x20 ChromaLink
	constexpr uint32_t SUPPORTED_DEVICE_ALL = 0x3F; // 63

	//! Application category values.
	constexpr uint32_t CATEGORY_APP = 0x01;
	constexpr uint32_t CATEGORY_GAME = 0x02;

	typedef struct APPINFOTYPE
	{
		char16_t Title[APPINFO_TITLE_LENGTH];
		char16_t Description[APPINFO_DESCRIPTION_LENGTH];
		struct AuthorType
		{
			char16_t Name[APPINFO_AUTHOR_NAME_LENGTH];
			char16_t Contact[APPINFO_AUTHOR_CONTACT_LENGTH];
		} Author;
		//! Always 63 (all devices). The C++ SDK declares this `const DWORD = 63`.
		uint32_t SupportedDevice;
		//! 1 = application, 2 = game.
		uint32_t Category;
	} APPINFOTYPE;

	// Guard the ABI: the native library reads this struct by layout.
	static_assert(sizeof(char16_t) == 2, "char16_t must be 2 bytes");
	static_assert(offsetof(APPINFOTYPE, Title) == 0, "APPINFOTYPE layout mismatch");
	static_assert(offsetof(APPINFOTYPE, Description) == 512, "APPINFOTYPE layout mismatch");
	static_assert(offsetof(APPINFOTYPE, Author) == 2560, "APPINFOTYPE layout mismatch");
	static_assert(offsetof(APPINFOTYPE, SupportedDevice) == 3584, "APPINFOTYPE layout mismatch");
	static_assert(offsetof(APPINFOTYPE, Category) == 3588, "APPINFOTYPE layout mismatch");
	static_assert(sizeof(APPINFOTYPE) == 3592, "APPINFOTYPE layout mismatch");
}
