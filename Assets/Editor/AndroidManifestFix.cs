#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;

/// <summary>Keeps the app offline: removes the Internet permission Unity adds. Also declares the text-to-speech lookup that Android 11 and later require.</summary>
public sealed class AndroidManifestFix : IPostGenerateGradleAndroidProject
{
    const string A = "http://schemas.android.com/apk/res/android", T = "http://schemas.android.com/tools";
    public int callbackOrder => 100;
    public void OnPostGenerateGradleAndroidProject(string library)
    {
        // The launcher manifest wins when manifests are merged, so the removal has to be there.
        string path = Path.Combine(Path.GetDirectoryName(library), "launcher", "src", "main", "AndroidManifest.xml"); var d = new XmlDocument(); d.Load(path); var root = d.DocumentElement;
        foreach (XmlNode n in root.SelectNodes("uses-permission | queries")) root.RemoveChild(n);
        foreach (var name in new[] { "android.permission.INTERNET", "android.permission.ACCESS_NETWORK_STATE" })
        {
            var p = d.CreateElement("uses-permission"); p.SetAttribute("name", A, name); p.SetAttribute("node", T, "remove"); root.AppendChild(p);
        }
        var action = d.CreateElement("action"); action.SetAttribute("name", A, "android.intent.action.TTS_SERVICE"); var q = d.CreateElement("queries"); q.AppendChild(d.CreateElement("intent")).AppendChild(action); root.AppendChild(q); d.Save(path);
    }
}
#endif
