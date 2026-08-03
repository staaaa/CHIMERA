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
}
