using System.Reflection;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Mod;
using Range = SemanticVersioning.Range;

namespace viniWW2Collection;

public record ModMetadata : IModMetadata
{
    public string ModGuid { get; init; } = "com.vinihns.vinisweaponpack";
    public string Name { get; init; } = "Vini's Weapon Pack";
    public string Author { get; init; } = "viniHNS";
    public List<string>? Contributors { get; init; }
    public SemanticVersioning.Version Version { get; init; } = new("1.0.0");
    public Range SptVersion { get; init; } = new("~4.1.6");
    public bool HasPrepatcher { get; init; } = false;
    public List<string>? Incompatibilities { get; init; }

    public Dictionary<string, Range>? ModDependencies { get; init; } = new()
    {
        { "com.wtt.commonlib", new Range("~3.0.6") },
        { "com.vinihns.lotsofammo", new Range("~2.0.2") },
    };

    public string? Url { get; init; } = "https://github.com/viniHNS/Vini-s-Weapon-pack";
    public string License { get; init; } = "MIT";
}

// runs right after WTT-CommonLib (Preload); new items must exist before the profiles are loaded
[Injectable(TypePriority = OnLoadOrder.Preload + 2)]
public class viniWW2CollectionMod(
    WTTServerCommonLib.WTTServerCommonLib wttCommon,
    IReadOnlyList<SptMod> loadedMods,
    ISptLogger<viniWW2CollectionMod> logger) : IOnLoad
{
    private const string M1873Guid = "com.vinihns.m1873";

    public async Task OnLoadAsync(CancellationToken cancellationToken)
    {
        var assembly = Assembly.GetExecutingAssembly();

        await wttCommon.CustomItemServiceExtended.CreateCustomItems(assembly);
        await wttCommon.CustomWeaponPresetService.CreateCustomWeaponPresets(assembly);
        await wttCommon.CustomLocaleService.CreateCustomLocales(assembly);
        await wttCommon.CustomAssortSchemeService.CreateCustomAssortSchemes(assembly);

        logger.Success("[Vini's Weapon Pack] loaded.");

        // The Rolling Block's .45-70 offers are the same ones the M1873 mod registers (same ids, levels and prices); when
        // that mod is installed it owns them, so they are added only when it is NOT. The custom path replaces the default folder.
        if (loadedMods.Any(mod => mod.ModMetadata.ModGuid == M1873Guid))
        {
            logger.Info("[Vini's Weapon Pack] M1873 'Trapdoor' is installed: the .45-70 rounds are sold through that mod.");
            return;
        }

        await wttCommon.CustomAssortSchemeService.CreateCustomAssortSchemes(assembly, Path.Combine("db", "SharedAssortSchemes", "m1873"));
        logger.Success("[Vini's Weapon Pack] M1873 'Trapdoor' not found: .45-70 rounds put on sale at Jaeger.");
    }
}
