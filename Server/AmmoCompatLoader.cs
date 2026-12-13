using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Spt.Tables;

namespace LotsOfAmmo;

// Some own rounds are created at Preload + 1, before the mods that add their guns (Make Shotguns Great Again and
// M1873 run at Preload + 2). Those guns list their rounds by id, so the new ones are added here, after every mod
// has created its items: wherever a chamber, cartridge or slot filter lists the reference round, the new round is
// added too. Covers the four own .410 rounds (reference: a round of the same length) and the .45-70 Black Powder
// (reference: the Core-Lokt SP). Nothing to do (and no error) when no such gun exists.
[Injectable(TypePriority = OnLoadOrder.PostLoad + 100)]
public class AmmoCompatLoader(
    TemplateTable templateTable,
    ISptLogger<AmmoCompatLoader> logger) : IOnLoad
{
    // New round -> a round that every gun of its caliber already lists.
    private static readonly (MongoId New, MongoId Reference, string Name)[] Pairs =
    [
        (new("a0ae9869d401be5ee7f1a218"), new("6aea74e19d394c03816fd104"), ".410 AP-410 (.410/76 slug)"),
        (new("d3df42e5726f078825dac891"), new("36d2e4ec1ac64ab19d477d5b"), ".410 flechette (.410/76 buckshot)"),
        (new("b6b025b308d30e4a1ab61b12"), new("225fd87e0b4eadfdee2697b2"), ".410 Magnum (.410/65 buckshot)"),
        (new("7991784067e0516ca504cf79"), new("6aea74e19d394c03816fd104"), ".410 FRAG-410 (.410/76 slug)"),
        (new("2eb0cac6b76045bab388b160"), new("a2706c278469074839aad6b0"), ".45-70 Black Powder (Core-Lokt SP)"),
    ];

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        foreach (var (newId, referenceId, name) in Pairs)
        {
            if (!templateTable.Items.ContainsKey(newId))
            {
                continue;
            }

            var touched = 0;
            foreach (var item in templateTable.Items.Values)
            {
                if (item.Properties == null || item.Id == newId)
                {
                    continue;
                }

                foreach (var slots in new[] { item.Properties.Chambers, item.Properties.Cartridges, item.Properties.Slots })
                {
                    foreach (var slot in slots ?? [])
                    {
                        foreach (var filter in slot.Properties?.Filters ?? [])
                        {
                            // Add returns false when the id is already there, so a second run changes nothing.
                            if (filter.Filter != null && filter.Filter.Contains(referenceId) && filter.Filter.Add(newId))
                            {
                                touched++;
                            }
                        }
                    }
                }
            }

            logger.Info($"[LotsOfAmmo] {name}: added to {touched} gun/magazine filter(s).");
        }

        return Task.CompletedTask;
    }
}
