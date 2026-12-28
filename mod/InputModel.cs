using System;

namespace SilkSongKeyExtensionMod{
    public enum Command { Left, Right, Up, Down, Attack, Dash, Skill, Needle, Map, Tools }

    // Pure input state machine
    public sealed class InputModel{
        public struct Keys{
            public bool A, D, W, S, Attack, UpAttack, DownAttack, Dash, DownDash;
            public bool Skill, UpSkill, DownSkill, Q, E, F, Caps, Needle, Map, Tools;

            public bool Held(Command command){
                switch (command){
                    case Command.Left: return A;
                    case Command.Right: return D;
                    case Command.Up: return W;
                    case Command.Down: return S;
                    case Command.Attack: return Attack;
                    case Command.Dash: return Dash;
                    case Command.Skill: return Skill;
                    case Command.Needle: return Needle;
                    case Command.Map: return Map;
                    default: return false;
                }
            }
        }
        public readonly bool[] State = new bool[10];
        public bool OverridesHorizontal { get; private set; }
        private Keys previous;
        private int preferredDirection, turnDirection;
        private bool turningAttack, actionStarted;
        private double turnAt, actionAt;
        private bool releaseUp, releaseDown;

        public static Keys MergeNative(Keys configured, Keys native){
            configured.A |= native.A;
            configured.D |= native.D;
            configured.W |= native.W;
            configured.S |= native.S;
            configured.Attack |= native.Attack;
            configured.Dash |= native.Dash;
            configured.Skill |= native.Skill;
            configured.Needle |= native.Needle;
            configured.Map |= native.Map;
            return configured;
        }

        public void Reset(){
            Array.Clear(State, 0, State.Length);
            OverridesHorizontal = false;
            previous = default(Keys);
            preferredDirection = turnDirection = 0;
            actionStarted = releaseUp = releaseDown = false;
        }

        public void Step(Keys k, double now, double turnDelay, bool lastDirectionWins = true){
            if (k.A && !previous.A) preferredDirection = -1;
            if (k.D && !previous.D) preferredDirection = 1;
            bool finished = false;
            if (turnDirection == 0){
                if (k.Q && !previous.Q) Start(-1, true, now);
                else if (k.E && !previous.E) Start(1, true, now);
                else if (k.Caps && !previous.Caps) Start(-1, false, now);
                else if (k.F && !previous.F) Start(1, false, now);
            }
            if (turnDirection != 0){
                if (!actionStarted && now - turnAt >= turnDelay){
                    actionStarted = true;
                    actionAt = now;
                }
                bool held = turningAttack ? (turnDirection < 0 ? k.Q : k.E) :
                    (turnDirection < 0 ? k.Caps : k.F);
                finished = actionStarted && !held && now - actionAt >= 0.016;
            }

            bool attack = k.Attack || k.UpAttack || k.DownAttack ||
                (turnDirection != 0 && turningAttack && actionStarted && !finished);
            bool skill = k.Skill || k.UpSkill || k.DownSkill;
            bool dash = k.Dash || k.DownDash ||
                (turnDirection != 0 && !turningAttack && actionStarted && !finished);
            // Keep direction through the release tick, so charged attacks see it
            bool keepUp = releaseUp && (State[(int)Command.Attack] && !attack ||
                State[(int)Command.Skill] && !skill);
            bool keepDown = releaseDown && (State[(int)Command.Attack] && !attack ||
                State[(int)Command.Skill] && !skill || State[(int)Command.Dash] && !dash);
            State[(int)Command.Up] = k.W || k.UpAttack || k.UpSkill || keepUp;
            State[(int)Command.Down] = k.S || k.DownAttack || k.DownSkill || k.DownDash || keepDown;
            releaseUp = k.UpAttack || k.UpSkill;
            releaseDown = k.DownAttack || k.DownSkill || k.DownDash;
            OverridesHorizontal = turnDirection != 0 || (lastDirectionWins && k.A && k.D);
            int direction = turnDirection != 0 ? turnDirection :
                (k.A && k.D ? preferredDirection : k.A ? -1 : k.D ? 1 : 0);
            State[(int)Command.Left] = turnDirection == 0 && !lastDirectionWins ? k.A : direction < 0;
            State[(int)Command.Right] = turnDirection == 0 && !lastDirectionWins ? k.D : direction > 0;
            State[(int)Command.Attack] = attack;
            State[(int)Command.Dash] = dash;
            State[(int)Command.Skill] = skill;
            State[(int)Command.Needle] = k.Needle;
            State[(int)Command.Map] = k.Map;
            State[(int)Command.Tools] = k.Tools;
            if (finished) turnDirection = 0; // Restore movement after this release tick
            previous = k;
        }

        private void Start(int direction, bool attack, double now){
            turnDirection = direction;
            turningAttack = attack;
            turnAt = now;
            actionStarted = false;
        }
    }
}
