// WYVRN SDK for Godot .NET (C#), with no native plugin DLL.
//
// This is the C# alternative to the GDExtension in addons/wyvrnsdk. It calls the
// WYVRN exports of the Razer Chromatic library (RzChromatic64.dll / RzChromatic.dll,
// installed by Razer Synapse) directly, like the Unity WYVRN SDK
// (https://github.com/WyvrnOfficial/Unity_WyvrnSDK). Method names match the Unity and
// C++ SDKs: IsWyvrnSDKAvailable, CoreInitSDK, CoreSetEventName, CoreUnInit.
//
// Like the C++ SDK, the library is only loaded from the Windows system folder, and it
// must be version 2.0.2.0 or newer and signed by "Razer USA Ltd.". Define
// NO_CHECK_WYVRNSDK_LIBRARY_SIGNATURE to skip the signature check during development.
//
// This file does not depend on Godot, so it can be unit tested with plain `dotnet test`.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;

namespace WyvrnSDK
{
	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	public struct APPINFOTYPE
	{
		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
		public string Title;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 1024)]
		public string Description;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
		public string Author_Name;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
		public string Author_Contact;

		/// <summary>Always 63 (all devices). Set by CoreInitSDK.</summary>
		public uint SupportedDevice;

		/// <summary>1 = application, 2 = game.</summary>
		public uint Category;
	}

	public static class RazerErrors
	{
		public const int RZRESULT_INVALID = -1;
		public const int RZRESULT_SUCCESS = 0;
		public const int RZRESULT_ACCESS_DENIED = 5;
		public const int RZRESULT_INVALID_HANDLE = 6;
		public const int RZRESULT_NOT_SUPPORTED = 50;
		public const int RZRESULT_INVALID_PARAMETER = 87;
		public const int RZRESULT_SERVICE_NOT_ACTIVE = 1062;
		public const int RZRESULT_SINGLE_INSTANCE_APP = 1152;
		public const int RZRESULT_DEVICE_NOT_CONNECTED = 1167;
		public const int RZRESULT_NOT_FOUND = 1168;
		public const int RZRESULT_REQUEST_ABORTED = 1235;
		public const int RZRESULT_ALREADY_INITIALIZED = 1247;
		public const int RZRESULT_RESOURCE_DISABLED = 4309;
		public const int RZRESULT_DEVICE_NOT_AVAILABLE = 4319;
		public const int RZRESULT_NOT_VALID_STATE = 5023;
		public const int RZRESULT_NO_MORE_ITEMS = 259;
		public const int RZRESULT_DLL_NOT_FOUND = 6023;
		public const int RZRESULT_DLL_INVALID_SIGNATURE = 6033;
		public const int RZRESULT_FAILED = unchecked((int)0x80004005);
	}

	/// <summary>The three WYVRN exports. Implemented by the native library, or by a fake in tests.</summary>
	public interface IWyvrnLibrary
	{
		int CoreInitSDK(ref APPINFOTYPE appInfo);
		int CoreSetEventName(string name);
		int CoreUnInit();
		void Unload();
	}

	public static class WyvrnAPI
	{
		/// <summary>Version of this SDK (same as WyvrnSDK.get_version() in the GDExtension).</summary>
		public const string SdkVersion = "1.0.0";

		public const uint SUPPORTED_DEVICE_ALL = 63;
		public const uint CATEGORY_APP = 1;
		public const uint CATEGORY_GAME = 2;

		/// <summary>Minimum Chromatic library version with the WYVRN exports (same as the C++ SDK).</summary>
		public static readonly Version MinLibraryVersion = new Version(2, 0, 2, 0);

		/// <summary>Where errors are reported. In Godot, set to Godot.GD.PushError.</summary>
		public static Action<string> LogError = message => Console.Error.WriteLine(message);

		/// <summary>Loads the library: returns a result code and, on success, the library.</summary>
		public delegate int LibraryLoader(out IWyvrnLibrary library);

		private static LibraryLoader _loader = NativeLibraryLoader.Load;
		private static IWyvrnLibrary _library;
		private static bool _invalidSignature;
		private static bool _initialized;

		/// <summary>Last result returned by the library or loader.</summary>
		public static int LastResult { get; private set; }

		/// <summary>
		/// True if the Chromatic library is installed, recent enough, signed by Razer and has the
		/// WYVRN exports. Loads the library on first call.
		/// </summary>
		public static bool IsWyvrnSDKAvailable()
		{
			return InitAPI() == RazerErrors.RZRESULT_SUCCESS;
		}

		/// <summary>True between a successful CoreInitSDK and CoreUnInit.</summary>
		public static bool IsInitialized()
		{
			return _library != null && _initialized;
		}

		/// <summary>Builds an APPINFOTYPE. Strings are truncated to fit the native struct.</summary>
		public static APPINFOTYPE CreateAppInfo(string title, string description, string authorName, string authorContact, uint category = CATEGORY_GAME)
		{
			return new APPINFOTYPE
			{
				Title = Truncate(title, 255),
				Description = Truncate(description, 1023),
				Author_Name = Truncate(authorName, 255),
				Author_Contact = Truncate(authorContact, 255),
				SupportedDevice = SUPPORTED_DEVICE_ALL,
				Category = category,
			};
		}

		public static int CoreInitSDK(ref APPINFOTYPE appInfo)
		{
			if (appInfo.Category != CATEGORY_APP && appInfo.Category != CATEGORY_GAME)
			{
				LogError("WyvrnAPI.CoreInitSDK: Category must be 1 (app) or 2 (game).");
				return LastResult = RazerErrors.RZRESULT_INVALID_PARAMETER;
			}
			int result = InitAPI();
			if (result != RazerErrors.RZRESULT_SUCCESS)
			{
				return result;
			}
			if (_initialized)
			{
				return RazerErrors.RZRESULT_SUCCESS;
			}
			appInfo.SupportedDevice = SUPPORTED_DEVICE_ALL;
			appInfo.Title = Truncate(appInfo.Title, 255);
			appInfo.Description = Truncate(appInfo.Description, 1023);
			appInfo.Author_Name = Truncate(appInfo.Author_Name, 255);
			appInfo.Author_Contact = Truncate(appInfo.Author_Contact, 255);

			result = _library.CoreInitSDK(ref appInfo);
			if (result == RazerErrors.RZRESULT_SUCCESS)
			{
				_initialized = true;
			}
			return LastResult = result;
		}

		public static int CoreSetEventName(string name)
		{
			if (_library == null || !_initialized)
			{
				return RazerErrors.RZRESULT_INVALID;
			}
			if (name == null)
			{
				return LastResult = RazerErrors.RZRESULT_INVALID_PARAMETER;
			}
			return LastResult = _library.CoreSetEventName(name);
		}

		public static int CoreUnInit()
		{
			if (_library == null || !_initialized)
			{
				return RazerErrors.RZRESULT_SUCCESS;
			}
			int result = _library.CoreUnInit();
			if (result == RazerErrors.RZRESULT_SUCCESS)
			{
				_initialized = false;
			}
			return LastResult = result;
		}

		/// <summary>CoreUnInit, then release the library.</summary>
		public static void Shutdown()
		{
			CoreUnInit();
			_library?.Unload();
			_library = null;
			_initialized = false;
		}

		/// <summary>Replace how the library is loaded (tests). Shuts down the current library first.</summary>
		public static void SetLibraryLoader(LibraryLoader loader)
		{
			Shutdown();
			_loader = loader ?? NativeLibraryLoader.Load;
			_invalidSignature = false;
			LastResult = RazerErrors.RZRESULT_SUCCESS;
		}

		private static int InitAPI()
		{
			if (_invalidSignature)
			{
				return LastResult = RazerErrors.RZRESULT_DLL_INVALID_SIGNATURE;
			}
			if (_library != null)
			{
				return RazerErrors.RZRESULT_SUCCESS;
			}
			int result;
			IWyvrnLibrary library;
			try
			{
				result = _loader(out library);
			}
			catch (Exception ex)
			{
				LogError("WyvrnAPI: failed to load the Chromatic library: " + ex.Message);
				return LastResult = RazerErrors.RZRESULT_DLL_NOT_FOUND;
			}
			if (result == RazerErrors.RZRESULT_DLL_INVALID_SIGNATURE)
			{
				_invalidSignature = true;
			}
			if (result != RazerErrors.RZRESULT_SUCCESS || library == null)
			{
				return LastResult = (result != RazerErrors.RZRESULT_SUCCESS ? result : RazerErrors.RZRESULT_INVALID);
			}
			_library = library;
			return LastResult = RazerErrors.RZRESULT_SUCCESS;
		}

		internal static string Truncate(string value, int maxLength)
		{
			if (string.IsNullOrEmpty(value))
			{
				return string.Empty;
			}
			if (value.Length <= maxLength)
			{
				return value;
			}
			// Don't split a surrogate pair.
			int length = char.IsHighSurrogate(value[maxLength - 1]) ? maxLength - 1 : maxLength;
			return value.Substring(0, length);
		}
	}


	/// <summary>Loads RzChromatic64.dll from the Windows system folder, like the WYVRN C++ SDK.</summary>
	public static class NativeLibraryLoader
	{
		public static string LibraryPath
		{
			get
			{
				string name = Environment.Is64BitProcess ? "RzChromatic64.dll" : "RzChromatic.dll";
				return Path.Combine(Environment.SystemDirectory, name);
			}
		}

		public static int Load(out IWyvrnLibrary library)
		{
			library = null;
			if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
			{
				return RazerErrors.RZRESULT_DLL_NOT_FOUND;
			}
			string path = LibraryPath;
			if (!File.Exists(path))
			{
				return RazerErrors.RZRESULT_DLL_NOT_FOUND;
			}
			if (!IsVersionSameOrNewer(path))
			{
				WyvrnAPI.LogError("WyvrnAPI: detected old version of the Chromatic library.");
				return RazerErrors.RZRESULT_DLL_NOT_FOUND;
			}
#if !NO_CHECK_WYVRNSDK_LIBRARY_SIGNATURE
			if (!SignatureCheck.IsSignedByRazer(path))
			{
				WyvrnAPI.LogError("WyvrnAPI: the Chromatic library has an invalid signature.");
				return RazerErrors.RZRESULT_DLL_INVALID_SIGNATURE;
			}
#endif
			IntPtr handle = NativeLibrary.Load(path);
			if (!NativeLibrary.TryGetExport(handle, "PluginCoreInitSDK", out IntPtr init) ||
				!NativeLibrary.TryGetExport(handle, "PluginCoreSetEventName", out IntPtr setEventName) ||
				!NativeLibrary.TryGetExport(handle, "PluginCoreUnInit", out IntPtr uninit))
			{
				WyvrnAPI.LogError("WyvrnAPI: the Chromatic library is missing WYVRN exports.");
				NativeLibrary.Free(handle);
				return RazerErrors.RZRESULT_INVALID;
			}
			library = new NativeWyvrnLibrary(handle, init, setEventName, uninit);
			return RazerErrors.RZRESULT_SUCCESS;
		}

		public static bool IsVersionSameOrNewer(string path)
		{
			FileVersionInfo info = FileVersionInfo.GetVersionInfo(path);
			Version version = new Version(info.FileMajorPart, info.FileMinorPart, info.FileBuildPart, info.FilePrivatePart);
			return version >= WyvrnAPI.MinLibraryVersion;
		}

		private sealed class NativeWyvrnLibrary : IWyvrnLibrary
		{
			[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
			private delegate int InitDelegate(ref APPINFOTYPE appInfo);

			[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
			private delegate int SetEventNameDelegate([MarshalAs(UnmanagedType.LPWStr)] string name);

			[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
			private delegate int UnInitDelegate();

			private IntPtr _handle;
			private readonly InitDelegate _init;
			private readonly SetEventNameDelegate _setEventName;
			private readonly UnInitDelegate _uninit;

			public NativeWyvrnLibrary(IntPtr handle, IntPtr init, IntPtr setEventName, IntPtr uninit)
			{
				_handle = handle;
				_init = Marshal.GetDelegateForFunctionPointer<InitDelegate>(init);
				_setEventName = Marshal.GetDelegateForFunctionPointer<SetEventNameDelegate>(setEventName);
				_uninit = Marshal.GetDelegateForFunctionPointer<UnInitDelegate>(uninit);
			}

			public int CoreInitSDK(ref APPINFOTYPE appInfo) => _init(ref appInfo);
			public int CoreSetEventName(string name) => _setEventName(name);
			public int CoreUnInit() => _uninit();

			public void Unload()
			{
				if (_handle != IntPtr.Zero)
				{
					NativeLibrary.Free(_handle);
					_handle = IntPtr.Zero;
				}
			}
		}
	}

#if !NO_CHECK_WYVRNSDK_LIBRARY_SIGNATURE
	internal static class SignatureCheck
	{
		private static readonly Guid WINTRUST_ACTION_GENERIC_VERIFY_V2 = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");

		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		private struct WINTRUST_FILE_INFO
		{
			public uint cbStruct;
			public string pcwszFilePath;
			public IntPtr hFile;
			public IntPtr pgKnownSubject;
		}

		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		private struct WINTRUST_DATA
		{
			public uint cbStruct;
			public IntPtr pPolicyCallbackData;
			public IntPtr pSIPClientData;
			public uint dwUIChoice;
			public uint fdwRevocationChecks;
			public uint dwUnionChoice;
			public IntPtr pFile;
			public uint dwStateAction;
			public IntPtr hWVTStateData;
			public IntPtr pwszURLReference;
			public uint dwProvFlags;
			public uint dwUIContext;
			public IntPtr pSignatureSettings;
		}

		[DllImport("wintrust.dll", CharSet = CharSet.Unicode)]
		private static extern int WinVerifyTrust(IntPtr hwnd, [MarshalAs(UnmanagedType.LPStruct)] Guid pgActionID, ref WINTRUST_DATA pWVTData);

		private const uint WTD_UI_NONE = 2;
		private const uint WTD_REVOKE_NONE = 0;
		private const uint WTD_CHOICE_FILE = 1;
		private const uint WTD_STATEACTION_VERIFY = 1;
		private const uint WTD_STATEACTION_CLOSE = 2;

		public static bool IsSignedByRazer(string path)
		{
			return IsTrusted(path) && SignerIsRazer(path);
		}

		private static bool IsTrusted(string path)
		{
			var fileInfo = new WINTRUST_FILE_INFO
			{
				cbStruct = (uint)Marshal.SizeOf<WINTRUST_FILE_INFO>(),
				pcwszFilePath = path,
			};
			IntPtr pFile = Marshal.AllocHGlobal(Marshal.SizeOf<WINTRUST_FILE_INFO>());
			try
			{
				Marshal.StructureToPtr(fileInfo, pFile, false);
				var data = new WINTRUST_DATA
				{
					cbStruct = (uint)Marshal.SizeOf<WINTRUST_DATA>(),
					dwUIChoice = WTD_UI_NONE,
					fdwRevocationChecks = WTD_REVOKE_NONE,
					dwUnionChoice = WTD_CHOICE_FILE,
					pFile = pFile,
					dwStateAction = WTD_STATEACTION_VERIFY,
				};
				int status = WinVerifyTrust(IntPtr.Zero, WINTRUST_ACTION_GENERIC_VERIFY_V2, ref data);
				data.dwStateAction = WTD_STATEACTION_CLOSE;
				WinVerifyTrust(IntPtr.Zero, WINTRUST_ACTION_GENERIC_VERIFY_V2, ref data);
				return status == 0;
			}
			finally
			{
				Marshal.DestroyStructure<WINTRUST_FILE_INFO>(pFile);
				Marshal.FreeHGlobal(pFile);
			}
		}

		private static bool SignerIsRazer(string path)
		{
			try
			{
#pragma warning disable SYSLIB0057 // CreateFromSignedFile reads the Authenticode signer.
				using X509Certificate certificate = X509Certificate.CreateFromSignedFile(path);
#pragma warning restore SYSLIB0057
				using var certificate2 = new X509Certificate2(certificate);
				string name = certificate2.GetNameInfo(X509NameType.SimpleName, false);
				return string.Equals(name, "Razer USA Ltd.", StringComparison.OrdinalIgnoreCase);
			}
			catch (Exception)
			{
				return false;
			}
		}
	}
#endif
}
