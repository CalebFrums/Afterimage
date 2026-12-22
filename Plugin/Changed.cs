using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using Lumina.Excel.Sheets;

namespace Afterimage;

// Who is something else right now? Asked four times a second while a fight is on the screen: a player whose model is no longer their own
// (0) has been turned into the creature with that model. Some spells only leave a status behind; those are in a list (Shapes.OfStatus).
public sealed class Changed(IDataManager data)
{
    private readonly Dictionary<int, Shape> _known = [];
    private long _next;

    public unsafe void Look(Sight sight)
    {
        var now = Environment.TickCount64;
        if (now < _next)
            return;
        _next = now + 250;
        sight.Shapes.Clear();
        if (sight.Radar == null)
            return;
        var all = CharacterManager.Instance();
        if (all == null)
            return;
        foreach (var p in all->BattleCharas)
        {
            var c = p.Value;
            if (c == null || c->ObjectKind != ObjectKind.Pc)
                continue;
            var shape = Shape.None;
            foreach (ref readonly var s in c->StatusManager.Status)
                if (s.StatusId != 0 && Shapes.OfStatus(s.StatusId) is var by && by != Shape.None && (shape is Shape.None or Shape.Other))
                    shape = by;
            if (shape is Shape.None or Shape.Other && c->ModelContainer.ModelCharaId is > 0 and var model)
                shape = OfModel(model);
            if (shape != Shape.None)
                sight.Shapes[(int)(c->EntityId % 1000003)] = shape;
        }
    }

    private Shape OfModel(int id)
    {
        if (!_known.TryGetValue(id, out var res))
            _known[id] = res = data.GetExcelSheet<ModelChara>().GetRowOrDefault((uint)id) is { } m ? Shapes.OfModel(m.Type, m.Model) : Shape.Other;
        return res;
    }
}
