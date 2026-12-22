using CommonHouse.Story;
using UnityEngine;

namespace CommonHouse.House
{
    /// <summary>A change the household has made that shows only while its condition holds, such as a second chair.</summary>
    public sealed class HouseTrace : MonoBehaviour
    {
        [SerializeField] private string condition;
        [SerializeField] private GameObject content;

        public string Condition => condition;
        public Transform Content => content.transform;
        public bool Shown => content.activeSelf;

        public void Configure(string shownWhen, GameObject shown)
        {
            condition = shownWhen;
            content = shown;
        }

        public void Refresh(SeasonState state)
        {
            var holds = Story.Condition.Parse(condition).Holds(state.Has);
            if (content.activeSelf != holds) content.SetActive(holds);
        }
    }
}
