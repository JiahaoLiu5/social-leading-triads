using System;
using System.Collections.Generic;
using DemoKit;
using UnityEngine;

namespace SocialLeading.AllInOne
{
    /// <summary>
    /// The instruction boards and survey panels of the local user. Boards hang in the seat frame, at the same places as in
    /// the original scenes, and exist only during their step.
    /// </summary>
    public sealed class BoardSet : MonoBehaviour
    {
        /// <summary>A board prefab and its pose in the seat frame.</summary>
        [Serializable]
        public sealed class Board
        {
            public BoardId id;
            public GameObject prefab;
            public Vector3 position;
            public float yaw;
        }

        [SerializeField] private Board[] boards = Array.Empty<Board>();

        private readonly List<GameObject> shown = new List<GameObject>();
        private readonly List<SurveyPanel> surveys = new List<SurveyPanel>();

        /// <summary>Raised when the last open survey of the step was submitted.</summary>
        public event Action AllSubmitted;

        /// <summary>What is shown right now.</summary>
        public BoardId Current { get; private set; }

        public IReadOnlyList<GameObject> Shown => shown;

        public IReadOnlyList<SurveyPanel> Surveys => surveys;

        public bool HasOpenSurveys
        {
            get
            {
                foreach (SurveyPanel s in surveys) if (!s.IsSubmitted) return true;
                return false;
            }
        }

        /// <summary>Presses Confirm on the first survey that is still open, for the Enter key.</summary>
        public void SubmitOpen()
        {
            foreach (SurveyPanel s in surveys)
            {
                if (s.IsSubmitted) continue;
                s.Submit();
                return;
            }
        }

        public void Show(TriadRole role, BoardId ids, int seed, bool quick)
        {
            HideAll();
            if (!role.HasSeat()) return;
            Current = ids;
            Pose frame = SeatMap.Frame(role);
            transform.SetPositionAndRotation(frame.position, frame.rotation);
            foreach (Board board in boards)
            {
                if ((ids & board.id) == 0) continue;
                GameObject go = Instantiate(board.prefab, transform);
                go.name = board.prefab.name;
                go.transform.localPosition = board.position;
                go.transform.localRotation = Quaternion.Euler(0f, board.yaw, 0f);
                shown.Add(go);
                foreach (VariantBoard variant in go.GetComponentsInChildren<VariantBoard>(true)) variant.Apply(seed, role);
                foreach (SurveyPanel survey in go.GetComponentsInChildren<SurveyPanel>(true))
                {
                    survey.Begin(role, quick);
                    survey.Submitted += OnSubmitted;
                    surveys.Add(survey);
                }
            }
        }

        public void HideAll()
        {
            Current = BoardId.None;
            foreach (GameObject go in shown)
            {
                if (go == null) continue;
                var panel = go.GetComponent<DemoPanel>();
                if (panel != null) panel.Hide(false, true);
                else Destroy(go);
            }
            shown.Clear();
            surveys.Clear();
        }

        private void OnSubmitted(SurveyPanel panel)
        {
            if (!HasOpenSurveys) AllSubmitted?.Invoke();
        }
    }
}
