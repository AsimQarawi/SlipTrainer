using UnityEngine;

namespace SlipTrainer
{
    /// <summary>
    /// Shows the ring and the boxer behind the menus, from another place for each screen.
    /// Never in the headset: a view that moves by itself makes people sick.
    /// </summary>
    [DefaultExecutionOrder(100)] // after the player's own view has moved
    public class MenuCamera : MonoBehaviour
    {
        /// <summary>A view of something: turned around it, from this far, and with it off centre by "across" (-1 to 1).</summary>
        struct Shot
        {
            public Vector3 Target;
            public float Turn, Tip, Distance, Across, View;
        }

        const float GlideSeconds = 0.45f;

        [SerializeField] TrainerGame game;
        [SerializeField] OpponentView opponent;
        [SerializeField] Camera view;

        Shot shot;
        Shot speed;
        bool showing;
        float playView;

        void Awake()
        {
            playView = view.fieldOfView;
            if (VrRig.Active) enabled = false;
        }

        void LateUpdate()
        {
            if (game.Paused || !game.Choosing)
            {
                if (showing) view.fieldOfView = playView;
                showing = false;
                return;
            }

            Shot goal = Goal();
            if (!showing) shot = goal;
            showing = true;
            shot.Target = Vector3.SmoothDamp(shot.Target, goal.Target, ref speed.Target, GlideSeconds);
            shot.Turn = Mathf.SmoothDampAngle(shot.Turn, goal.Turn, ref speed.Turn, GlideSeconds);
            shot.Tip = Mathf.SmoothDamp(shot.Tip, goal.Tip, ref speed.Tip, GlideSeconds);
            shot.Distance = Mathf.SmoothDamp(shot.Distance, goal.Distance, ref speed.Distance, GlideSeconds);
            shot.Across = Mathf.SmoothDamp(shot.Across, goal.Across, ref speed.Across, GlideSeconds);
            shot.View = Mathf.SmoothDamp(shot.View, goal.View, ref speed.View, GlideSeconds);

            Quaternion turn = Quaternion.Euler(shot.Tip, shot.Turn, 0f);
            float halfWidth = Mathf.Tan(shot.View * 0.5f * Mathf.Deg2Rad) * view.aspect;
            float aside = Mathf.Atan(shot.Across * halfWidth) * Mathf.Rad2Deg;
            view.fieldOfView = shot.View;
            view.transform.SetPositionAndRotation(shot.Target + turn * Vector3.back * shot.Distance, turn * Quaternion.Euler(0f, -aside, 0f));
        }

        /// <summary>Close views stay inside the ropes, which would otherwise fill the picture.</summary>
        Shot Goal()
        {
            float sway = Mathf.Sin(Time.unscaledTime * 0.35f);
            Vector3 ring = new Vector3(0f, 0.9f, SparGame.CentreZ), boxer = opponent.Home;
            switch (game.Screen)
            {
                case TrainerScreen.Title:
                    return new Shot { Target = ring, Turn = -45f + Time.unscaledTime * 4f, Tip = 24f, Distance = 8.2f, View = 55f };
                case TrainerScreen.Body:
                    return new Shot { Target = ring, Turn = 35f + 4f * sway, Tip = 20f, Distance = 7f, Across = 0.3f, View = 50f };
                case TrainerScreen.Opponents:
                case TrainerScreen.Warning:
                    return new Shot { Target = boxer + Vector3.up * 1.1f, Turn = 6f + 3f * sway, Tip = 6f, Distance = 2.3f, Across = 0.42f, View = 48f };
                case TrainerScreen.Versus:
                    return new Shot { Target = boxer + Vector3.up * 1.3f, Turn = 2f, Tip = 4f, Distance = 1.9f, Across = 0.45f, View = 42f };
                case TrainerScreen.Training:
                    return new Shot { Target = boxer + Vector3.up * 1.05f, Turn = 12f + 3f * sway, Tip = 6f, Distance = 2.3f, Across = 0.5f, View = 54f };
                case TrainerScreen.Results:
                case TrainerScreen.Decision:
                    return new Shot { Target = boxer + Vector3.up * 1.05f, Turn = -4f + 3f * sway, Tip = 6f, Distance = 2.3f, Across = 0.5f, View = 54f };
                default:
                    return new Shot { Target = boxer + Vector3.up * 1f, Turn = 10f + 3f * sway, Tip = 6f, Distance = 2.3f, Across = 0.42f, View = 54f };
            }
        }
    }
}
