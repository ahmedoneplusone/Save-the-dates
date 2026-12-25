// Forget the cached manifest and import the teen kid's art, so every size and pivot comes from the updated manifest.
var t = System.Type.GetType("Alhaq.EditorTools.ArtImport, Alhaq.Editor");
if (t == null)
    foreach (var a in System.AppDomain.CurrentDomain.GetAssemblies()) { t = a.GetType("Alhaq.EditorTools.ArtImport"); if (t != null) break; }
if (t == null) return "ArtImport not found";
t.GetField("_manifest", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, null);
string root = "Assets/_Game/Resources/Art/";
// run with: unity command script eval --file Tools/teen/reimport.cs (after install_teen.py); it takes every picture
// listed in out/specs.json (the dress-up kit) and out_bust/specs.json (the eating loader's close-up), whichever exist
var files = new System.Collections.Generic.List<string>();
foreach (var dir in new[] { "out", "out_bust" })
{
    var path = System.IO.Path.Combine(UnityEngine.Application.dataPath, "..", "Tools", "teen", dir, "specs.json");
    if (!System.IO.File.Exists(path)) continue;
    var specs = System.IO.File.ReadAllText(path);
    foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(specs, "\"file\": \"([^\"]+)\"")) files.Add(m.Groups[1].Value);
}
UnityEditor.AssetDatabase.Refresh();
var sb = new System.Text.StringBuilder();
int ok = 0;
foreach (var f in files)
{
    UnityEditor.AssetDatabase.ImportAsset(root + f, UnityEditor.ImportAssetOptions.ForceUpdate);
    var ti = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(root + f);
    if (ti == null) { sb.Append(f + ":missing "); continue; }
    ok++;
    if (f.Contains("pouch") || f.Contains("look_school") || f.Contains("arm_hem_white") || f.Contains("icon_hair_kadash") || f.Contains("scarf"))
        sb.Append(f.Substring(f.LastIndexOf('/') + 1)).Append(" ppu=").Append(ti.spritePixelsPerUnit).Append(" pivot=").Append(ti.spritePivot.ToString("F3")).Append("; ");
}
return ok + " of " + files.Count + " imported. " + sb.ToString();
