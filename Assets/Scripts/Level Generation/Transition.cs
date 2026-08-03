using UnityEngine;

namespace Level_Generation
{
    public class Transition:MonoBehaviour
    {
        [SerializeField] private Connector entryConnector;
        [SerializeField] private Connector exitConnector;

        public Connector EntryConnector => entryConnector;
        public Connector ExitConnector => exitConnector;
    }
}