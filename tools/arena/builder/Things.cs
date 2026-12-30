using System.Numerics;
using Curling;

/// <summary>
/// What the game moves: the stones and the brooms. They stand far away from the hall in even light, so that what is kept
/// in their corners is only how open each spot is. The tint's gloss says what a spot is: 1.6 the team's colour, 1.9 steel.
/// </summary>
sealed class Things : Builder
{
    public Things(Model model, List<Lamp> lamps, Art art) : base(model, lamps, art, Zone.Things) { }

    static readonly Vector4 Team = Rgb(255, 255, 255, 1.6f), Bolt = Rgb(214, 218, 224, 1.9f);

    public void Build()
    {
        m.Split = 0f;
        One("Stone", 500f, () => CurlingStone(true, 56, 18, 26, Team, Bolt)); One("Stone far", 502f, () => CurlingStone(false, 18, 6, 6, Team, Bolt));
        One("Broom head", 504f, () => BroomHead(Team, Bolt)); One("Broom shaft", 506f, () => BroomShaft(Team));
        m.Own = null; m.Split = Split;
    }

    void One(string name, float x, Action build) { m.Own = name; m.Pivots[name] = new(x, 0f, 0f); In(Move(x, 0f, 0f), build); }
}
