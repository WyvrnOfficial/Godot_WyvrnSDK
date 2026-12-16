#include "wyvrn_app_info.h"

#include <godot_cpp/core/class_db.hpp>

using namespace godot;

void WyvrnAppInfo::_bind_methods()
{
	ClassDB::bind_method(D_METHOD("set_title", "value"), &WyvrnAppInfo::set_title);
	ClassDB::bind_method(D_METHOD("get_title"), &WyvrnAppInfo::get_title);
	ClassDB::bind_method(D_METHOD("set_description", "value"), &WyvrnAppInfo::set_description);
	ClassDB::bind_method(D_METHOD("get_description"), &WyvrnAppInfo::get_description);
	ClassDB::bind_method(D_METHOD("set_author_name", "value"), &WyvrnAppInfo::set_author_name);
	ClassDB::bind_method(D_METHOD("get_author_name"), &WyvrnAppInfo::get_author_name);
	ClassDB::bind_method(D_METHOD("set_author_contact", "value"), &WyvrnAppInfo::set_author_contact);
	ClassDB::bind_method(D_METHOD("get_author_contact"), &WyvrnAppInfo::get_author_contact);
	ClassDB::bind_method(D_METHOD("set_category", "value"), &WyvrnAppInfo::set_category);
	ClassDB::bind_method(D_METHOD("get_category"), &WyvrnAppInfo::get_category);

	ADD_PROPERTY(PropertyInfo(Variant::STRING, "title"), "set_title", "get_title");
	ADD_PROPERTY(PropertyInfo(Variant::STRING, "description", PROPERTY_HINT_MULTILINE_TEXT), "set_description", "get_description");
	ADD_PROPERTY(PropertyInfo(Variant::STRING, "author_name"), "set_author_name", "get_author_name");
	ADD_PROPERTY(PropertyInfo(Variant::STRING, "author_contact"), "set_author_contact", "get_author_contact");
	ADD_PROPERTY(PropertyInfo(Variant::INT, "category", PROPERTY_HINT_ENUM, "App:1,Game:2"), "set_category", "get_category");

	BIND_ENUM_CONSTANT(CATEGORY_APP);
	BIND_ENUM_CONSTANT(CATEGORY_GAME);
}
