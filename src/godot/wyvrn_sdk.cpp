#include "wyvrn_sdk.h"

#include "../wyvrn/WyvrnAPI.h"
#include "../wyvrn/WyvrnErrors.h"
#include "../wyvrn/WyvrnVersion.h"

#include <godot_cpp/core/class_db.hpp>
#include <godot_cpp/variant/char_string.hpp>
#include <godot_cpp/variant/dictionary.hpp>
#include <godot_cpp/variant/utility_functions.hpp>

#include <string>

using namespace godot;

namespace
{
	::WyvrnSDK::WyvrnAPI& Api()
	{
		return ::WyvrnSDK::WyvrnAPI::Instance();
	}

	std::u16string ToU16(const String& value)
	{
		const Char16String utf16 = value.utf16();
		return std::u16string(utf16.get_data(), static_cast<size_t>(utf16.length()));
	}
}

bool godot::WyvrnSDK::is_available()
{
	return Api().InitAPI() == RZRESULT_SUCCESS;
}

int godot::WyvrnSDK::init_sdk(const Ref<WyvrnAppInfo>& app_info)
{
	if (app_info.is_null())
	{
		UtilityFunctions::push_error("WyvrnSDK.init_sdk: app_info is null.");
		return RZRESULT_INVALID_PARAMETER;
	}
	const int category = app_info->get_category();
	if (category != WyvrnAppInfo::CATEGORY_APP && category != WyvrnAppInfo::CATEGORY_GAME)
	{
		UtilityFunctions::push_error("WyvrnSDK.init_sdk: category must be CATEGORY_APP (1) or CATEGORY_GAME (2).");
		return RZRESULT_INVALID_PARAMETER;
	}

	::WyvrnSDK::APPINFOTYPE appInfo = ::WyvrnSDK::MakeAppInfo(
		ToU16(app_info->get_title()),
		ToU16(app_info->get_description()),
		ToU16(app_info->get_author_name()),
		ToU16(app_info->get_author_contact()),
		static_cast<uint32_t>(category));

	return Api().CoreInitSDK(&appInfo);
}

int godot::WyvrnSDK::set_event_name(const String& name)
{
	const Char16String utf16 = name.utf16();
	return Api().CoreSetEventName(utf16.get_data());
}

int godot::WyvrnSDK::uninit()
{
	return Api().CoreUnInit();
}

bool godot::WyvrnSDK::is_initialized()
{
	return Api().IsInitialized();
}

int godot::WyvrnSDK::get_last_result()
{
	return Api().GetLastResult();
}

String godot::WyvrnSDK::get_version()
{
	return WYVRN_GODOT_SDK_VERSION_STRING;
}

String godot::WyvrnSDK::get_result_name(int result)
{
	switch (result)
	{
	case RZRESULT_INVALID: return "RZRESULT_INVALID";
	case RZRESULT_SUCCESS: return "RZRESULT_SUCCESS";
	case RZRESULT_ACCESS_DENIED: return "RZRESULT_ACCESS_DENIED";
	case RZRESULT_INVALID_HANDLE: return "RZRESULT_INVALID_HANDLE";
	case RZRESULT_NOT_SUPPORTED: return "RZRESULT_NOT_SUPPORTED";
	case RZRESULT_INVALID_PARAMETER: return "RZRESULT_INVALID_PARAMETER";
	case RZRESULT_SERVICE_NOT_ACTIVE: return "RZRESULT_SERVICE_NOT_ACTIVE";
	case RZRESULT_SINGLE_INSTANCE_APP: return "RZRESULT_SINGLE_INSTANCE_APP";
	case RZRESULT_DEVICE_NOT_CONNECTED: return "RZRESULT_DEVICE_NOT_CONNECTED";
	case RZRESULT_NOT_FOUND: return "RZRESULT_NOT_FOUND";
	case RZRESULT_REQUEST_ABORTED: return "RZRESULT_REQUEST_ABORTED";
	case RZRESULT_ALREADY_INITIALIZED: return "RZRESULT_ALREADY_INITIALIZED";
	case RZRESULT_RESOURCE_DISABLED: return "RZRESULT_RESOURCE_DISABLED";
	case RZRESULT_DEVICE_NOT_AVAILABLE: return "RZRESULT_DEVICE_NOT_AVAILABLE";
	case RZRESULT_NOT_VALID_STATE: return "RZRESULT_NOT_VALID_STATE";
	case RZRESULT_NO_MORE_ITEMS: return "RZRESULT_NO_MORE_ITEMS";
	case RZRESULT_DLL_NOT_FOUND: return "RZRESULT_DLL_NOT_FOUND";
	case RZRESULT_DLL_INVALID_SIGNATURE: return "RZRESULT_DLL_INVALID_SIGNATURE";
	case RZRESULT_FAILED: return "RZRESULT_FAILED";
	default: return "RZRESULT_UNKNOWN(" + String::num_int64(result) + ")";
	}
}


void godot::WyvrnSDK::_bind_methods()
{
	ClassDB::bind_static_method("WyvrnSDK", D_METHOD("is_available"), &godot::WyvrnSDK::is_available);
	ClassDB::bind_static_method("WyvrnSDK", D_METHOD("init_sdk", "app_info"), &godot::WyvrnSDK::init_sdk);
	ClassDB::bind_static_method("WyvrnSDK", D_METHOD("set_event_name", "name"), &godot::WyvrnSDK::set_event_name);
	ClassDB::bind_static_method("WyvrnSDK", D_METHOD("uninit"), &godot::WyvrnSDK::uninit);
	ClassDB::bind_static_method("WyvrnSDK", D_METHOD("is_initialized"), &godot::WyvrnSDK::is_initialized);
	ClassDB::bind_static_method("WyvrnSDK", D_METHOD("get_last_result"), &godot::WyvrnSDK::get_last_result);
	ClassDB::bind_static_method("WyvrnSDK", D_METHOD("get_result_name", "result"), &godot::WyvrnSDK::get_result_name);
	ClassDB::bind_static_method("WyvrnSDK", D_METHOD("get_version"), &godot::WyvrnSDK::get_version);


	ClassDB::bind_integer_constant("WyvrnSDK", "", "RZRESULT_INVALID", RZRESULT_INVALID);
	ClassDB::bind_integer_constant("WyvrnSDK", "", "RZRESULT_SUCCESS", RZRESULT_SUCCESS);
	ClassDB::bind_integer_constant("WyvrnSDK", "", "RZRESULT_ACCESS_DENIED", RZRESULT_ACCESS_DENIED);
	ClassDB::bind_integer_constant("WyvrnSDK", "", "RZRESULT_INVALID_HANDLE", RZRESULT_INVALID_HANDLE);
	ClassDB::bind_integer_constant("WyvrnSDK", "", "RZRESULT_NOT_SUPPORTED", RZRESULT_NOT_SUPPORTED);
	ClassDB::bind_integer_constant("WyvrnSDK", "", "RZRESULT_INVALID_PARAMETER", RZRESULT_INVALID_PARAMETER);
	ClassDB::bind_integer_constant("WyvrnSDK", "", "RZRESULT_SERVICE_NOT_ACTIVE", RZRESULT_SERVICE_NOT_ACTIVE);
	ClassDB::bind_integer_constant("WyvrnSDK", "", "RZRESULT_SINGLE_INSTANCE_APP", RZRESULT_SINGLE_INSTANCE_APP);
	ClassDB::bind_integer_constant("WyvrnSDK", "", "RZRESULT_DEVICE_NOT_CONNECTED", RZRESULT_DEVICE_NOT_CONNECTED);
	ClassDB::bind_integer_constant("WyvrnSDK", "", "RZRESULT_NOT_FOUND", RZRESULT_NOT_FOUND);
	ClassDB::bind_integer_constant("WyvrnSDK", "", "RZRESULT_REQUEST_ABORTED", RZRESULT_REQUEST_ABORTED);
	ClassDB::bind_integer_constant("WyvrnSDK", "", "RZRESULT_ALREADY_INITIALIZED", RZRESULT_ALREADY_INITIALIZED);
	ClassDB::bind_integer_constant("WyvrnSDK", "", "RZRESULT_RESOURCE_DISABLED", RZRESULT_RESOURCE_DISABLED);
	ClassDB::bind_integer_constant("WyvrnSDK", "", "RZRESULT_DEVICE_NOT_AVAILABLE", RZRESULT_DEVICE_NOT_AVAILABLE);
	ClassDB::bind_integer_constant("WyvrnSDK", "", "RZRESULT_NOT_VALID_STATE", RZRESULT_NOT_VALID_STATE);
	ClassDB::bind_integer_constant("WyvrnSDK", "", "RZRESULT_NO_MORE_ITEMS", RZRESULT_NO_MORE_ITEMS);
	ClassDB::bind_integer_constant("WyvrnSDK", "", "RZRESULT_DLL_NOT_FOUND", RZRESULT_DLL_NOT_FOUND);
	ClassDB::bind_integer_constant("WyvrnSDK", "", "RZRESULT_DLL_INVALID_SIGNATURE", RZRESULT_DLL_INVALID_SIGNATURE);
	ClassDB::bind_integer_constant("WyvrnSDK", "", "RZRESULT_FAILED", RZRESULT_FAILED);
}
