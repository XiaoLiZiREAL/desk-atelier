using System;

namespace DeskMate
{
    internal enum UmaruForm { Outside, Home }
    internal enum UmaruBeat { Waiting, GoingHome, GoingOut }

    // One role and a private animation state. No wardrobe or click input.
    internal sealed class UmaruFormClock
    {
        internal const long OutsideDwell = 90000, HomeDwell = 180000;
        internal const long TransitionLength = 1600, SwapAt = 880, ReturnSwapAt = 700;
        // A delayed dispatcher tick must not skip the cape-cover beat.
        internal const long MaxTransitionStep = 80;
        private long previous, due, phase;
        private bool wasSafe;
        internal UmaruForm Form { get; private set; }
        internal UmaruBeat Beat { get; private set; }
        internal long Phase { get { return phase; } }

        internal UmaruFormClock(long now, UmaruForm initial)
        {
            previous = now;
            Form = initial;
            Schedule(now);
        }

        private void Schedule(long now)
        {
            Beat = UmaruBeat.Waiting;
            phase = 0;
            due = now + (Form == UmaruForm.Home ? HomeDwell : OutsideDwell);
        }

        // safe must exclude any busy scene, dragging, jump/landing, sleep,
        // live media/focus (including controller yield), or a hidden pet.
        internal void Tick(long now, bool safe, bool sceneBoundary, bool assetsReady)
        {
            if (now < previous) return;
            long delta = now - previous;
            previous = now;
            bool advance = safe && wasSafe && assetsReady;
            wasSafe = safe && assetsReady;

            if (!assetsReady)
            {
                // Missing art must not produce partial animation or blank frames.
                Schedule(now);
                return;
            }

            if (Beat == UmaruBeat.Waiting)
            {
                if (now < due || !safe || !sceneBoundary) return;
                Beat = Form == UmaruForm.Outside ? UmaruBeat.GoingHome : UmaruBeat.GoingOut;
                return;
            }

            if (!advance) return;
            phase += Math.Min(delta, MaxTransitionStep);
            if (phase >= (Beat == UmaruBeat.GoingHome ? SwapAt : ReturnSwapAt))
                Form = Beat == UmaruBeat.GoingHome ? UmaruForm.Home : UmaruForm.Outside;
            if (phase >= TransitionLength) Schedule(now);
        }
    }
}
