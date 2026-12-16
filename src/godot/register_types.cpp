#include "register_types.h"

#include "wyvrn_app_info.h"
#include "wyvrn_sdk.h"
#include "../wyvrn/WyvrnAPI.h"

#include <gdextension_interface.h>
#include <godot_cpp/core/defs.hpp>
#include <godot_cpp/godot.hpp>

using namespace godot;

void initialize_wyvrnsdk_module(ModuleInitializationLevel p_level)
{
	if (p_level != MODULE_INITIALIZATION_LEVEL_SCENE)
	{
		return;
	}
	GDREGISTER_CLASS(godot::WyvrnAppInfo);
	GDREGISTER_ABSTRACT_CLASS(godot::WyvrnSDK);
}

void uninitialize_wyvrnsdk_module(ModuleInitializationLevel p_level)
{
	if (p_level != MODULE_INITIALIZATION_LEVEL_SCENE)
	{
		return;
	}
	// Same as godot_gdnative_terminate in the Godot Chroma SDK plugin:
	// make sure the SDK is uninitialized and the library released on exit.
	::WyvrnSDK::WyvrnAPI::Instance().Shutdown();
}

extern "C"
{
	GDExtensionBool GDE_EXPORT wyvrnsdk_library_init(
		GDExtensionInterfaceGetProcAddress p_get_proc_address,
		const GDExtensionClassLibraryPtr p_library,
		GDExtensionInitialization* r_initialization)
	{
		GDExtensionBinding::InitObject init_obj(p_get_proc_address, p_library, r_initialization);
		init_obj.register_initializer(initialize_wyvrnsdk_module);
		init_obj.register_terminator(uninitialize_wyvrnsdk_module);
		init_obj.set_minimum_library_initialization_level(MODULE_INITIALIZATION_LEVEL_SCENE);
		return init_obj.init();
	}
}
