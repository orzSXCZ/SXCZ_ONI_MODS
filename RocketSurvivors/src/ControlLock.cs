using System.Collections.Generic;

namespace RocketSurvivors
{
    // Use one handler object per controller. Also remove transferred handlers on hot-plug.
    internal sealed class ControlLock
    {
        private sealed class Blocker : IInputHandler
        {
            public string handlerName => "RocketSurvivors";
            public KInputHandler inputHandler { get; set; }
            public void OnKeyDown(KButtonEvent e) => e.Consumed = true;
            public void OnKeyUp(KButtonEvent e) => e.Consumed = true;
        }

        private readonly List<KInputController> controllers = new List<KInputController>();
        private readonly List<Blocker> blockers = new List<Blocker>();

        internal void Refresh()
        {
            GameInputManager input = Global.GetInputManager();
            for (int i = 0; i < input.GetControllerCount(); i++)
            {
                Attach(input.GetController(i));
            }
        }

        internal void Attach(KInputController controller)
        {
            if (controllers.Contains(controller)) return;
            var blocker = new Blocker();
            controllers.Add(controller);
            blockers.Add(blocker);
            KInputHandler.Push(controller, blocker);
        }

        internal void Release()
        {
            foreach (var controller in controllers)
                foreach (var blocker in blockers)
                    KInputHandler.Remove(controller, blocker);
            controllers.Clear();
            blockers.Clear();
        }
    }
}
