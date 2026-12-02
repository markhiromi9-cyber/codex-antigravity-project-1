using UnityEngine;
using static CrimsonKagura.MaterialLibrary;

namespace CrimsonKagura
{
    public sealed class MikoRigBuilder : MonoBehaviour
    {
        public Transform Body, Hand, Tip;
        bool showcase;
        float presentationWeight;
        public bool Showcase
        {
            get => showcase;
            set
            {
                showcase = value;
                if (value) presentationWeight = 1;
                if (Hand) Hand.gameObject.SetActive(!value);
                if (grasp) grasp.enabled = !value;
                if (reach) reach.gameObject.SetActive(value);
                if (head) Pose(Move.Idle, 0, 0);
            }
        }

        readonly Transform[] shoulder = new Transform[2];
        readonly Transform[] forearm = new Transform[2];
        readonly Transform[] drape = new Transform[2];
        readonly Transform[] thigh = new Transform[2];
        readonly Transform[] shin = new Transform[2];
        readonly Transform[] hair = new Transform[2];
        readonly Transform[] train = new Transform[2];
        Transform head, tail, reach, freePalm;
        Renderer grasp;
        Renderer[] surfaces;
        MaterialPropertyBlock flash;
        float flashLeft, phase, gait, previousYaw, clothFollow, turnBank;

        public void Build()
        {
            var model = CharacterModel.Load("StarMaiden");
            Body = Group(transform, "Dancer", Vector3.zero);
            model.Attach(Body, "Bodice", Vector3.zero);
            head = Group(Body, "Head", new Vector3(0, 1.68f, -.006f));
            model.Attach(head, "Portrait", Vector3.zero);

            // The painted face keeps its authored projection coordinates as the head turns.
            const float headScale = .49f;
            var face = model.Attach(head, "Face", Vector3.down * (1.559f * headScale));
            face.localScale = Vector3.one * headScale;

            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                string suffix = side < 0 ? "L" : "R";
                shoulder[i] = model.Attach(Body, "Arm" + suffix, new Vector3(side * .178f, 1.395f, -.002f));
                forearm[i] = model.Attach(shoulder[i], "Sleeve" + suffix, new Vector3(0, -.223f, .002f));
                drape[i] = model.Attach(forearm[i], "Drape" + suffix, new Vector3(side * .064f, -.132f, -.045f));
                var palm = model.Attach(forearm[i], "Hand" + suffix, new Vector3(0, -.202f, .035f));
                if (side > 0)
                {
                    grasp = palm.GetComponent<Renderer>();
                    reach = model.Attach(forearm[i], "Reach", palm.localPosition);
                    reach.localRotation = Quaternion.Euler(-12, 24, -8);
                    reach.gameObject.SetActive(false);
                    Hand = model.Attach(palm, "Wand", new Vector3(0, -.056f, .039f));
                    Hand.localRotation = Quaternion.Euler(-16, 48, -8);
                    Tip = Group(Hand, "Star tip", new Vector3(0, 0, .953f));
                }
                else freePalm = palm;
                thigh[i] = model.Attach(Body, "Thigh" + suffix, new Vector3(side * .090f, .954f, 0));
                shin[i] = model.Attach(thigh[i], "Boot" + suffix, new Vector3(0, -.439f, .007f));
                hair[i] = model.Attach(head, "Mantle" + suffix, new Vector3(side * .077f, .041f, -.080f));
                train[i] = model.Attach(Body, "Train" + suffix, new Vector3(side * .158f, .99f, -.033f));
            }
            tail = model.Attach(Body, "Tail", new Vector3(0, .947f, -.10f));
            previousYaw = transform.eulerAngles.y;
            Pose(Move.Idle, 0, 0);
        }

        public void HitFlash()
        {
            if (surfaces == null)
            {
                surfaces = Body.GetComponentsInChildren<Renderer>();
                flash = new MaterialPropertyBlock();
            }
            flash.SetColor("_EmissionColor", Palette.KosodeIvory * 2.5f);
            foreach (var surface in surfaces) surface.SetPropertyBlock(flash);
            flashLeft = .07f;
        }

        public void Animate(float dt, float speed, CombatSimulation sim)
        {
            if (flashLeft > 0 && (flashLeft -= Time.unscaledDeltaTime) <= 0)
                foreach (var surface in surfaces) surface.SetPropertyBlock(null);
            presentationWeight = Mathf.MoveTowards(presentationWeight, showcase ? 1 : 0, dt * 5);
            phase += dt;
            gait = Mathf.MoveTowards(gait, speed, dt * 4);
            float yaw = transform.eulerAngles.y;
            float turn = dt > 0 ? Mathf.DeltaAngle(previousYaw, yaw) / dt : 0;
            turnBank = Mathf.Lerp(turnBank, Mathf.Clamp(turn * .029f, -6, 6), 1 - Mathf.Exp(-dt / .09f));
            previousYaw = yaw;
            float fraction = sim.Action == Move.Idle ? 0 : Mathf.Clamp01(sim.Age / Mathf.Max(.01f, sim.Data.Startup + sim.Data.Active));
            clothFollow = Mathf.Lerp(clothFollow, 9 * gait + Mathf.Sin(Mathf.PI * fraction) * 8, 1 - Mathf.Exp(-dt / .085f));
            Pose(sim.Action, sim.Combo, fraction);
        }

        void Pose(Move action, int combo, float t)
        {
            float step = Mathf.Sin(phase * Mathf.PI * 5);
            float breath = Mathf.Sin(phase * Mathf.PI * 1.2f);
            float beat = Mathf.Sin(t * Mathf.PI);
            float strike = action == Move.Light || action == Move.Finish ? beat : 0;
            bool aiming = action == Move.Ofuda || action == Move.Charged;
            bool guarding = action == Move.Parry;
            float spin = combo == 2 && action == Move.Light ? 360 * t : 0;
            float leap = combo == 3 && action == Move.Light ? .11f * beat : 0;
            float dip = action == Move.Dodge ? -.095f * beat : 0;
            Body.localPosition = Vector3.up * (.01f * breath + .031f * Mathf.Abs(step) * gait + leap + dip);
            Body.localRotation = Quaternion.Euler(1.2f + gait * 6 - dip * 80, spin + step * gait * 3, turnBank);
            head.localRotation = Quaternion.Euler(-2.5f - gait * 2, 3 + 2.7f * breath, -3 - turnBank * .36f);

            for (int i = 0; i < 2; i++)
            {
                int side = i == 0 ? -1 : 1;
                float stride = side * step * gait;
                float armPitch = -8 + stride * 24;
                float armYaw = side * (7 - 3 * breath);
                float armRoll = side * (16 + gait * 6 + 1.3f * breath);
                float elbow = -14 - Mathf.Max(0, stride) * 19;
                if (i == 1)
                {
                    armPitch -= strike * (combo == 3 ? 121 : 60);
                    armYaw += strike * (combo == 1 ? -105 : 100);
                    armRoll += strike * (combo == 1 ? 35 : 21);
                    if (guarding) { armPitch -= 42; armRoll -= 35; elbow -= 40; }
                }
                else
                {
                    // The free hand counterbalances the wand and lifts to cast an ofuda.
                    armRoll -= strike * 31;
                    if (aiming || action == Move.Ultimate) { armPitch -= 78; armRoll -= 17; elbow += 10; }
                    if (guarding) { armPitch -= 32; elbow -= 52; }
                }
                shoulder[i].localRotation = Quaternion.Euler(armPitch, armYaw, armRoll);
                forearm[i].localRotation = Quaternion.Euler(elbow, -side * 5, side * 3);
                thigh[i].localRotation = Quaternion.Euler(-stride * 27 - (i == 0 ? 3 : 0) + dip * 180, side * 3, side * 1.4f);
                shin[i].localRotation = Quaternion.Euler(3 + Mathf.Max(0, stride) * 29 - dip * 300, 0, 0);
                hair[i].localRotation = Quaternion.Euler(clothFollow * .72f, -turnBank * .72f, side * (1.6f * breath + clothFollow * .33f));
                train[i].localRotation = Quaternion.Euler(clothFollow + stride * 4, -turnBank, side * (clothFollow * .48f + breath * 2));
            }
            tail.localRotation = Quaternion.Euler(2 + breath * 4, Mathf.Sin(phase * 2.7f) * 10 - turnBank * 2, -gait * 8);
            freePalm.localPosition = Vector3.Lerp(new Vector3(0, -.202f, .035f), new Vector3(0, -.249f, .026f), presentationWeight);
            freePalm.localRotation = Quaternion.identity;
            if (presentationWeight > 0)
            {
                // Open palm, lifted heel and opposing shoulder line echo the character sheet.
                Body.localPosition += Vector3.left * (.035f * presentationWeight);
                Body.localRotation = Quaternion.Slerp(Body.localRotation, Quaternion.Euler(3, -9, 2), presentationWeight);
                head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(-3 - breath, 9, -13), presentationWeight);
                shoulder[1].localRotation = Quaternion.Slerp(shoulder[1].localRotation, Quaternion.Euler(-16, 9, 122 + breath * 2), presentationWeight);
                forearm[1].localRotation = Quaternion.Slerp(forearm[1].localRotation, Quaternion.Euler(-27, -10, 18 + breath), presentationWeight);
                // Figure-space directions keep the elbow out and the free hand in front of the sash.
                var elbowDirection = Quaternion.FromToRotation(Vector3.down, new Vector3(-.150f, -.149f, .065f));
                var wristDirection = Quaternion.FromToRotation(Vector3.down, new Vector3(.160f, -.148f, .130f));
                shoulder[0].localRotation = Quaternion.Slerp(shoulder[0].localRotation, elbowDirection, presentationWeight);
                forearm[0].rotation = Quaternion.Slerp(forearm[0].rotation, Body.rotation * wristDirection, presentationWeight);
                freePalm.rotation = Quaternion.Slerp(freePalm.rotation, Body.rotation * Quaternion.Euler(4, 5, 27), presentationWeight);
                thigh[1].localRotation = Quaternion.Slerp(thigh[1].localRotation, Quaternion.Euler(-14, 11, -10), presentationWeight);
                shin[1].localRotation = Quaternion.Slerp(shin[1].localRotation, Quaternion.Euler(88, -8, 32), presentationWeight);
                thigh[0].localRotation = Quaternion.Slerp(thigh[0].localRotation, Quaternion.Euler(-3, -4, -1), presentationWeight);
                shin[0].localRotation = Quaternion.Slerp(shin[0].localRotation, Quaternion.Euler(4, 0, 0), presentationWeight);
                tail.localRotation = Quaternion.Slerp(tail.localRotation, Quaternion.Euler(-4, 16 + 6 * breath, -12), presentationWeight);
            }
            for (int i = 0; i < drape.Length; i++)
            {
                int side = i == 0 ? -1 : 1;
                var gravity = Body.rotation * Quaternion.Euler(4 + clothFollow * .25f, side * (10 + turnBank), side * (8 + breath * 2));
                drape[i].rotation = Quaternion.Slerp(gravity, forearm[i].rotation, .08f + .15f * strike);
            }
            drape[1].localScale = new Vector3(1 + .08f * presentationWeight, 1 + .65f * presentationWeight, 1);
        }
    }
}
