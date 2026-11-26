using DemoKit;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>One answer box of a survey panel.</summary>
    [RequireComponent(typeof(DemoTarget))]
    public sealed class SurveyOption : MonoBehaviour
    {
        [SerializeField] private SurveyPanel panel;
        [SerializeField] private int item;
        [SerializeField] private int value;

        public int Item => item;

        public int Value => value;

        private void Awake() => GetComponent<DemoTarget>().Clicked += _ => panel.Answer(item, value);
    }
}
