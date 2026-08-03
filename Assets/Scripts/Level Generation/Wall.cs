using Level_Generation;
using UnityEngine;

class Wall: MonoBehaviour
{
    [SerializeField] private GameObject closedWall;
    [SerializeField] private GameObject openWall;
    [SerializeField] private Connector connector;
        
    public bool IsOpen => openWall.activeSelf;
    public void SetOpen(bool open)
    {
        openWall.SetActive(open);
        closedWall.SetActive(!open);
    }

    public Connector GetConnector()
    {
        return connector;
    }
}