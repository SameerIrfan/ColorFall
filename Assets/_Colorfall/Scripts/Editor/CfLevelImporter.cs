using System.IO;
using Colorfall.Core;
using Colorfall.Levels;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace Colorfall.EditorTools
{
    /// <summary>Imports .cflevel text files as LevelDefinition assets, validating them on import.</summary>
    [ScriptedImporter(3, "cflevel")]
    public sealed class CfLevelImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx)
        {
            string text = File.ReadAllText(ctx.assetPath);
            var def = ScriptableObject.CreateInstance<LevelDefinition>();
            def.source = text;
            try
            {
                var data = LevelParser.Parse(text, Path.GetFileName(ctx.assetPath));
                def.levelId = data.Id;
                def.world = data.World;
                def.number = data.Number;
                def.displayName = data.Name;
                foreach (var issue in LevelValidator.Validate(data))
                    ctx.LogImportWarning(Path.GetFileName(ctx.assetPath) + ": " + issue);
            }
            catch (LevelParseException e)
            {
                ctx.LogImportError(e.Message);
            }
            ctx.AddObjectToAsset("level", def);
            ctx.SetMainObject(def);
        }
    }
}
