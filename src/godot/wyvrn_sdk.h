#pragma once

#include "wyvrn_app_info.h"

#include <godot_cpp/classes/object.hpp>
#include <godot_cpp/classes/ref.hpp>
#include <godot_cpp/variant/dictionary.hpp>
#include <godot_cpp/variant/packed_string_array.hpp>
#include <godot_cpp/variant/string.hpp>

namespace godot
{
	//! Static WYVRN SDK API for GDScript / C#.
	//!
	//!   WyvrnSDK.is_available()          -> IsWyvrnSDKAvailable (Unity)
	//!   WyvrnSDK.init_sdk(app_info)      -> WyvrnAPI::CoreInitSDK
	//!   WyvrnSDK.set_event_name("Jump")  -> WyvrnAPI::CoreSetEventName
	//!   WyvrnSDK.uninit()                -> WyvrnAPI::CoreUnInit
	//!   WyvrnSDK.is_initialized()        -> UWyvrnSDKPluginBPLibrary::IsInitialized (Unreal)
	class WyvrnSDK : public Object
	{
		GDCLASS(WyvrnSDK, Object)

	public:
		static bool is_available();
		static int init_sdk(const Ref<WyvrnAppInfo>& app_info);
		static int set_event_name(const String& name);
		static int uninit();
		static bool is_initialized();
		static int get_last_result();
		static String get_result_name(int result);
		//! Version of this SDK, "1.0.0" (WyvrnVersion.h).
		static String get_version();


	protected:
		static void _bind_methods();
	};
}
