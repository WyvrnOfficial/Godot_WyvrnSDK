#pragma once

#include <godot_cpp/classes/resource.hpp>
#include <godot_cpp/variant/string.hpp>

namespace godot
{
	//! Application info passed to WyvrnSDK.init_sdk().
	//! Mirrors `WyvrnSDK::APPINFOTYPE` (C++), `WyvrnSDK.APPINFOTYPE` (Unity)
	//! and `FWyvrnSDKAppInfoType` (Unreal).
	class WyvrnAppInfo : public Resource
	{
		GDCLASS(WyvrnAppInfo, Resource)

	public:
		enum Category
		{
			CATEGORY_APP = 1,
			CATEGORY_GAME = 2,
		};

		void set_title(const String& value) { _title = value; }
		String get_title() const { return _title; }

		void set_description(const String& value) { _description = value; }
		String get_description() const { return _description; }

		void set_author_name(const String& value) { _author_name = value; }
		String get_author_name() const { return _author_name; }

		void set_author_contact(const String& value) { _author_contact = value; }
		String get_author_contact() const { return _author_contact; }

		void set_category(int value) { _category = value; }
		int get_category() const { return _category; }

	protected:
		static void _bind_methods();

	private:
		String _title;
		String _description;
		String _author_name;
		String _author_contact;
		int _category = CATEGORY_GAME;
	};
}

VARIANT_ENUM_CAST(WyvrnAppInfo::Category);
