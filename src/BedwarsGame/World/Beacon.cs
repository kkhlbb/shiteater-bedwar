using Microsoft.Xna.Framework;

namespace BedwarsGame;

public sealed class Beacon
{
    public int Id;
    public Vector2 Position;
    public TeamColor Team;
    public bool Active;
    public float DeployTimer;
    public bool Disrupted;
    public TeamColor? DisruptedBy;
    public float DisruptTimer;
    public float RallyTimer;
    public bool RallyUsed;

    public Beacon()
    {
    }

    public Beacon(int id)
    {
        Id = id;
    }

    public bool IsUsableByTeam(TeamColor team)
    {
        if (Team == team)
        {
            return !Disrupted;
        }

        return Disrupted && DisruptedBy == team;
    }

    public void Take(TeamColor newTeam)
    {
        Team = newTeam;
        Active = true;
        DeployTimer = 0f;
        Disrupted = false;
        DisruptedBy = null;
        DisruptTimer = 0f;
        RallyUsed = false;
        RallyTimer = 0f;
    }
}
