using System;
using System.Collections.Generic;
using System.Linq;
using Level_Generation;
using UnityEngine;
using Random = UnityEngine.Random;

public class Room : MonoBehaviour
{
    [SerializeField] private List<Wall> walls;
    
    
    public void RandomizeOpenings(int desiredOpenCount)
    {
        var shuffled = walls.OrderBy(_ => Random.value).ToList();
        for (int i = 0; i < shuffled.Count; i++)
            shuffled[i].SetOpen(i < desiredOpenCount);
    }

    public List<Connector> GetActiveConnectors()
    {
        return walls.Where(w => w.IsOpen).Select(w => w.GetConnector()).ToList();
    }

    public Connector ForceOpenRandomClosedWall()
    {
        var closedWalls = walls.Where(w => !w.IsOpen).ToList();
        if (closedWalls.Count == 0) return null;

        Wall randomWall = closedWalls[Random.Range(0, closedWalls.Count)];
        randomWall.SetOpen(true);
        return randomWall.GetConnector();
    }

    public void CloseUnusedOpenings()
    {
        foreach (Wall wall in walls)
        {
            if (wall.IsOpen && !wall.GetConnector().isUsed)
            {
                wall.SetOpen(false);
            }
        }
    }
}
