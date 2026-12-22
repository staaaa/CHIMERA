using System.Collections.Generic;
using System.Linq;
using Level_Generation;
using UnityEngine;

public enum RoomCategory
{
    Small,
    Medium,
    Arena,
    PerkMachine
}

public class Room : MonoBehaviour
{
    [SerializeField] private RoomCategory category;
    [SerializeField] private List<Wall> walls;

    private RoomEncounter _encounter;

    public RoomCategory Category => category;
    public IReadOnlyList<Wall> Walls => walls;
    public BoxCollider Bounds => GetComponent<BoxCollider>();

    public RoomEncounter Encounter
    {
        get
        {
            if (_encounter == null && !TryGetComponent(out _encounter))
                _encounter = gameObject.AddComponent<RoomEncounter>();
            return _encounter;
        }
    }

    /// <summary>There is nothing to fight with in this room, so its doors stay open.</summary>
    public bool IsCleared => Encounter.State == EncounterState.Cleared;

    public List<Connector> GetActiveConnectors()
    {
        return walls.Where(w => w.IsOpen).Select(w => w.GetConnector()).ToList();
    }

    /// <summary>Opens only the walls that have a corridor behind them.</summary>
    public void OpenOnlyUsedWalls()
    {
        foreach (Wall wall in walls)
        {
            wall.SetOpen(wall.GetConnector().isUsed);
        }
    }

    public bool ContainsPoint(Vector3 worldPoint)
    {
        return LevelGeometry.ContainsPoint(Bounds, worldPoint);
    }

    /// <summary>A free place on the floor, close to the middle of the room.</summary>
    public Vector3 GetPlayerSpawnPosition()
    {
        Vector3 center = transform.position;
        SpawnPoint closest = GetComponentsInChildren<SpawnPoint>()
            .Where(p => !p.IsFlying)
            .OrderBy(p => (p.transform.position - center).sqrMagnitude)
            .FirstOrDefault();

        return (closest != null ? closest.transform.position : center) + Vector3.up * 1.1f;
    }
}
