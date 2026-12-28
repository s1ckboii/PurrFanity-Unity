using System;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace PurrFanity.Installer
{
    // Unity can't pull git dependencies by itself, so this adds PurrFanity Core when it's missing or too old
    [InitializeOnLoad]
    internal static class CoreInstaller
    {
        private const string CoreName = "dev.purrnet.purrfanity.core";
        private const string CoreUrl = "https://github.com/s1ckboii/PurrFanity-Core.git";
        private const string Required = "0.4.0";
        private const string TriedKey = "PurrFanity.CoreInstaller.Tried";

        private static AddRequest _request;
        private static string _url;

        static CoreInstaller()
        {
            EditorApplication.delayCall += Check;
        }

        private static void Check()
        {
            var core = Find(CoreName);
            if (core != null && !Older(core.version, Required))
                return;

            // Once per editor session, so a failed add doesn't loop
            if (SessionState.GetBool(TriedKey, false))
                return;

            SessionState.SetBool(TriedKey, true);

            _url = CoreUrl + "#" + Branch();
            Debug.Log($"[PurrFanity] Adding PurrFanity Core {Required} from {_url}");
            _request = Client.Add(_url);
            EditorApplication.update += Wait;
        }

        private static void Wait()
        {
            if (!_request.IsCompleted)
                return;

            EditorApplication.update -= Wait;

            if (_request.Status == StatusCode.Failure)
                Debug.LogError($"[PurrFanity] Couldn't add PurrFanity Core: {_request.Error.message}\n" + $"Add it in Window > Package Manager > + > Add package from git URL: {_url}");
            else if (Older(_request.Result.version, Required))
                Debug.LogError($"[PurrFanity] Got PurrFanity Core {_request.Result.version}, this version needs {Required} or newer.");
        }

        // Core from the same branch PurrFanity came from, release otherwise
        private static string Branch()
        {
            var self = PackageInfo.FindForAssembly(typeof(CoreInstaller).Assembly);

            if (self != null && self.source == PackageSource.Git && self.packageId.EndsWith("#dev", StringComparison.Ordinal))
                return "dev";

            return "release";
        }

        private static PackageInfo Find(string name)
        {
            foreach (var package in PackageInfo.GetAllRegisteredPackages())
            {
                if (package.name == name)
                    return package;
            }

            return null;
        }

        private static bool Older(string version, string required)
        {
            if (!Version.TryParse(version.Split('-')[0], out var a) || !Version.TryParse(required, out var b))
                return false;

            return a < b;
        }
    }
}
