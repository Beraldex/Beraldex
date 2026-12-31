using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>O Max: um vira-lata caramelo feito de formas simples, com patas, rabo e cabeça animados.</summary>
    sealed class Cachorro
    {
        public readonly GameObject Go;
        public Vector3 Position, Target;
        public float Speed = 3.2f, RestYaw = 180;
        /// <summary>Deitado, como quem descansa perto do fogo.</summary>
        public bool Lying;
        float yaw = 180, joyUntil, step, lie;
        readonly Transform body, head, tail;
        readonly Transform[] legs = new Transform[4];
        static Mesh bodyMesh, headMesh, tailMesh, legMesh;

        static readonly Color Fur = Malha.Fixed(.80f, .52f, .24f), Light = Malha.Fixed(.96f, .82f, .60f), Dark = Malha.Fixed(.40f, .23f, .11f),
            Black = Malha.Fixed(.05f, .04f, .04f), Red = Malha.Fixed(.86f, .12f, .10f), Gold = Malha.Fixed(1.3f, 1f, .3f);

        public Cachorro(Transform parent)
        {
            Go = new GameObject("Max");
            Go.transform.SetParent(parent, false);
            Go.transform.localScale = Vector3.one * 1.5f;
            if (bodyMesh == null) Build();
            body = Part("corpo", bodyMesh, Go.transform, new Vector3(0, .52f, 0));
            head = Part("cabeca", headMesh, body, new Vector3(0, .24f, .42f));
            tail = Part("rabo", tailMesh, body, new Vector3(0, .12f, -.42f));
            for (int i = 0; i < 4; i++) legs[i] = Part("pata", legMesh, Go.transform, new Vector3(i % 2 == 0 ? -.13f : .13f, .46f, i < 2 ? .28f : -.30f));
        }

        static Transform Part(string name, Mesh mesh, Transform parent, Vector3 at)
        {
            var t = Modelos.Object(name, mesh, Malha.Tint(Color.white), parent, name == "corpo").transform;
            t.localPosition = at;
            return t;
        }

        static void Build()
        {
            var b = new Malha();
            b.Round(Vector3.zero, new Vector3(.36f, .38f, .98f), .18f, Fur);
            b.Round(new Vector3(0, .02f, .26f), new Vector3(.40f, .44f, .46f), .2f, Fur);          // peito
            b.Round(new Vector3(0, -.09f, .30f), new Vector3(.30f, .30f, .42f), .15f, Light);
            b.Round(new Vector3(0, .12f, -.02f), new Vector3(.24f, .20f, .74f), .1f, Dark);        // lombo mais escuro
            b.Round(new Vector3(0, .17f, .43f), new Vector3(.27f, .34f, .27f), .13f, Fur, Quaternion.Euler(28, 0, 0)); // pescoço
            b.Round(new Vector3(0, .16f, .45f), new Vector3(.32f, .09f, .32f), .045f, Red, Quaternion.Euler(28, 0, 0)); // coleira
            b.Round(new Vector3(0, .05f, .62f), new Vector3(.09f, .10f, .04f), .04f, Gold);
            bodyMesh = b.Build();

            var h = new Malha();
            h.Round(new Vector3(0, .14f, .08f), new Vector3(.34f, .32f, .36f), .16f, Fur);
            h.Round(new Vector3(0, .07f, .30f), new Vector3(.18f, .16f, .30f), .08f, Light);       // focinho
            h.Round(new Vector3(0, .13f, .45f), new Vector3(.09f, .07f, .07f), .035f, Black);
            h.Round(new Vector3(0, .01f, .36f), new Vector3(.09f, .03f, .18f), .015f, Red);        // língua
            foreach (int s in new[] { -1, 1 })
            {
                h.Round(new Vector3(s * .17f, .22f, .02f), new Vector3(.08f, .26f, .17f), .04f, Dark, Quaternion.Euler(0, 0, s * 24)); // orelhas caídas
                h.Round(new Vector3(s * .10f, .20f, .235f), Vector3.one * .06f, .03f, Black);
                h.Round(new Vector3(s * .105f, .215f, .262f), Vector3.one * .018f, .009f, Malha.Fixed(1.4f, 1.4f, 1.4f));
            }
            headMesh = h.Build();

            var t = new Malha();
            t.Round(new Vector3(0, .15f, -.10f), new Vector3(.09f, .40f, .10f), .045f, Fur, Quaternion.Euler(-34, 0, 0));
            t.Round(new Vector3(0, .32f, -.22f), new Vector3(.08f, .13f, .09f), .04f, Light, Quaternion.Euler(-34, 0, 0));
            tailMesh = t.Build();

            var l = new Malha();
            l.Round(new Vector3(0, -.18f, 0), new Vector3(.13f, .46f, .15f), .06f, Fur);
            l.Round(new Vector3(0, -.40f, .03f), new Vector3(.14f, .11f, .20f), .05f, Light);
            legMesh = l.Build();
        }

        public void Place(Vector3 at) { Position = Target = at; }
        public bool Moving => (Target - Position).sqrMagnitude > .003f;
        /// <summary>Pula de alegria por um instante.</summary>
        public void Cheer() => joyUntil = Time.unscaledTime + 1.6f;

        public void Update(float dt)
        {
            float now = Time.unscaledTime;
            bool joy = now < joyUntil, moving = Moving && !joy;
            if (moving)
            {
                var d = Target - Position;
                Position = Vector3.MoveTowards(Position, Target, Speed * dt);
                yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 1 - Mathf.Exp(-10 * dt));
                step += Speed * dt * 4.2f;
            }
            else yaw = Mathf.LerpAngle(yaw, joy ? 180 : RestYaw, 1 - Mathf.Exp(-6 * dt));

            lie = Mathf.MoveTowards(lie, Lying && !moving && !joy ? 1 : 0, dt * 3);
            float hop = joy ? Mathf.Abs(Mathf.Sin(now * 9)) * .32f : moving ? Mathf.Abs(Mathf.Sin(step)) * .05f : 0;
            Go.transform.localPosition = Position + Vector3.up * hop;
            Go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            body.localPosition = new Vector3(0, Mathf.Lerp(.52f, .22f, lie) + (moving ? 0 : Mathf.Sin(now * 3) * .008f), 0);
            body.localRotation = Quaternion.Euler(joy ? -14 : 0, 0, 0);
            head.localRotation = Quaternion.Euler(lie * 18 + (moving ? Mathf.Sin(step * 2) * 4 : Mathf.Sin(now * .7f) * 6), Mathf.Sin(now * .9f) * (moving ? 5 : 22), 0);
            tail.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(now * (joy ? 26 : moving ? 15 : 9)) * (lie > .5f ? 12 : 32));
            for (int i = 0; i < 4; i++)
            {
                // Trote: as patas em diagonal andam juntas.
                float swing = moving ? Mathf.Sin(step + (i == 0 || i == 3 ? 0 : Mathf.PI)) * 36 : 0;
                legs[i].localRotation = Quaternion.Euler(Mathf.Lerp(swing, i < 2 ? -82 : 82, lie), 0, 0);
                legs[i].localPosition = new Vector3(legs[i].localPosition.x, Mathf.Lerp(.46f, .14f, lie), i < 2 ? .28f : -.30f);
            }
        }
    }
}
