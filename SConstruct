#!/usr/bin/env python
# Builds the WYVRN SDK GDExtension for Godot 4.
#   scons platform=windows target=template_debug
#   scons platform=windows target=template_release
# Output goes to demo/addons/wyvrnsdk/bin/.

env = SConscript("godot-cpp/SConstruct")

# no_signature_check=yes skips the Razer signature check of RzChromatic64.dll,
# for the Chroma Emulator or unsigned development builds. Never ship it.
if ARGUMENTS.get("no_signature_check", "no") == "yes":
    env.Append(CPPDEFINES=["NO_CHECK_WYVRNSDK_LIBRARY_SIGNATURE"])

env.Append(CPPPATH=["src/"])

# Keep build-machine paths out of the binaries (MSVC writes full header paths into __FILE__).
if env.get("is_msvc", False):
    env.Append(CCFLAGS=["/d1trimfile:" + Dir("#").abspath + "\\"])


def version_resource(env):
    """Compiles src/godot/wyvrnsdk.rc with rc.exe (MSVC) or windres (MinGW)."""
    rc_file = "src/godot/wyvrnsdk.rc"
    if env.get("is_msvc", False):
        if "RES" not in env["BUILDERS"]:
            env.Tool("rc")
        return env.RES(rc_file)
    cc = env.subst("$CC")
    windres = cc[: -len("gcc")] + "windres" if cc.endswith("gcc") else "windres"
    nodes = env.Command(
        "src/godot/wyvrnsdk{}.res.o".format(env["suffix"]),
        rc_file,
        "{} -O coff -i $SOURCE -o $TARGET".format(windres),
    )
    for node in nodes:
        node.attributes.shared = 1  # linkable into the shared library
    return nodes
sources = Glob("src/wyvrn/*.cpp") + Glob("src/godot/*.cpp")

if env["platform"] == "windows":
    # Signature and version checks of RzChromatic64.dll (MSVC also gets these via #pragma comment).
    env.Append(LIBS=["wintrust", "crypt32", "version"])
    # Version resource (FileVersion / ProductVersion in the DLL's properties).
    sources.append(version_resource(env))

bin_dir = "demo/addons/wyvrnsdk/bin"
library = env.SharedLibrary(
    "{}/libwyvrnsdk{}{}".format(bin_dir, env["suffix"], env["SHLIBSUFFIX"]),
    source=sources,
)

env.NoCache(library)
Default(library)
