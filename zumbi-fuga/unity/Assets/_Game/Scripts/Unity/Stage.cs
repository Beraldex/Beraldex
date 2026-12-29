using System.Collections.Generic;
using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>
    /// Vagas, fila e horda animadas. As regras mudam na hora; aqui o desenho alcança o estado aos poucos.
    /// </summary>
    sealed class Stage
    {
        public const float DriveTime = 0.35f, FlyTime = 0.25f;
        const float QueueY = 300, SpotY = 405, SpotHeight = 190, Step = 72;

        sealed class CarView
        {
            public int Spot, Filled;
            public Vector2 From;
            public float Angle, Arrive, Leave = float.MaxValue;
            public readonly List<float> Boardings = new List<float>(); // quando cada um chega
        }

        struct Flight { public int CarId, Color, Variant; public float Start; }

        readonly Dictionary<int, CarView> views = new Dictionary<int, CarView>();
        readonly List<Flight> flights = new List<Flight>();
        GameState game;
        float horde;          // posição desenhada da horda, de 0 a 1
        float lastTime;
        int soundsPlayed;

        static float Now => Time.unscaledTime;
        float busyUntil;

        public bool Busy => Now < busyUntil;

        /// <summary>Redesenha o estado atual sem animar (fase nova ou desfazer).</summary>
        public void Reset(GameState state)
        {
            if (game != state) horde = 0;
            game = state;
            views.Clear();
            flights.Clear();
            busyUntil = 0;
            for (int i = 0; i < game.Slots.Count; i++)
                views[game.Slots[i].CarId] = new CarView { Spot = i, Filled = game.Slots[i].Filled, Arrive = -10 };
        }

        /// <summary>Anima a última jogada. arrived = carro que saiu do estacionamento, ou -1.</summary>
        public void Animate(int arrived, Rect from, float angle)
        {
            float start = Now;
            if (arrived >= 0)
            {
                views[arrived] = new CarView
                {
                    Spot = FreeSpot(), From = new Vector2(from.x + from.width / 2, from.y + from.height / 2),
                    Angle = angle, Arrive = Now
                };
                start += DriveTime;
            }

            int count = game.LastBoardings.Count;
            float gap = Mathf.Min(0.08f, 1.2f / Mathf.Max(1, count));
            for (int i = 0; i < count; i++)
            {
                int carId = game.LastBoardings[i];
                int index = game.Boarded - count + i;
                var flight = new Flight
                {
                    CarId = carId, Color = game.ColorAt(index), Variant = index, Start = start + i * gap
                };
                flights.Add(flight);
                views[carId].Filled++;
                views[carId].Boardings.Add(flight.Start + FlyTime);
            }

            foreach (var carId in game.LastDepartures)
            {
                var view = views[carId];
                view.Leave = view.Boardings.Count > 0 ? view.Boardings[view.Boardings.Count - 1] : start;
            }
            busyUntil = start + count * gap + FlyTime + DriveTime;
            soundsPlayed = 0;
        }

        int FreeSpot()
        {
            for (int spot = 0; ; spot++)
            {
                bool taken = false;
                foreach (var v in views.Values)
                    if (v.Spot == spot && v.Leave == float.MaxValue) taken = true;
                if (!taken) return spot;
            }
        }

        Rect SpotRect(int spot, float width)
        {
            float slot = (width - 60) / game.SlotCount;
            return new Rect(30 + spot * slot + slot / 2 - SpotHeight / 4, SpotY, SpotHeight / 2, SpotHeight);
        }

        public void DrawSpots(float width, GUIStyle style, System.Action boardSound)
        {
            float slot = (width - 60) / game.SlotCount;
            for (int i = 0; i < game.SlotCount; i++)
                Art.Panel(new Rect(30 + i * slot + 6, SpotY - 6, slot - 12, SpotHeight + 12), new Color(1, 1, 1, 0.10f));

            float now = Now;
            foreach (var pair in views)
            {
                var view = pair.Value;
                if (now > view.Leave + DriveTime) continue;
                var car = game.Level.Cars[pair.Key];
                var rect = SpotRect(view.Spot, width);
                float angle = 0;

                float arriving = (now - view.Arrive) / DriveTime;
                if (arriving < 1)
                {
                    float t = Mathf.SmoothStep(0, 1, arriving);
                    rect.x = Mathf.Lerp(view.From.x - rect.width / 2, rect.x, t);
                    rect.y = Mathf.Lerp(view.From.y - rect.height / 2, rect.y, t);
                    angle = Mathf.LerpAngle(view.Angle, 0, t);
                }
                float leaving = (now - view.Leave) / DriveTime;
                if (leaving > 0) rect.y -= leaving * leaving * 700;

                // O carro dá um solavanco a cada embarque.
                int waiting = 0;
                foreach (var landing in view.Boardings)
                {
                    if (landing > now) waiting++;
                    else if (now - landing < 0.1f) rect.y += 6;
                }

                Sprites.Vehicle(rect, car.Capacity, Art.Colors[car.Color], angle);
                if (arriving >= 1 && leaving <= 0)
                {
                    var tag = new Rect(rect.x - 5, rect.yMax - 70, rect.width + 10, 62);
                    Art.Panel(tag, new Color(0, 0, 0, 0.6f));
                    GUI.Label(tag, Art.Symbols[car.Color] + " " + (view.Filled - waiting) + "/" + car.Capacity, style);
                }
            }

            int started = 0;
            foreach (var flight in flights)
            {
                if (now < flight.Start) continue;
                started++;
                float t = (now - flight.Start) / FlyTime;
                if (t >= 1) continue;
                var target = SpotRect(views[flight.CarId].Spot, width);
                float x = Mathf.Lerp(36, target.x, t);
                float y = Mathf.Lerp(QueueY, target.y + 50, t) - Mathf.Sin(t * Mathf.PI) * 90;
                Sprites.Survivor(new Rect(x, y, 90, 90), flight.Variant, Art.Colors[flight.Color]);
            }
            if (started > soundsPlayed)
            {
                soundsPlayed = started;
                boardSound();
            }
        }

        public void DrawQueue(GUIStyle style)
        {
            int pending = 0;
            foreach (var flight in flights)
                if (flight.Start > Now) pending++;

            // Quem ainda não pulou continua na fila.
            int first = game.Boarded - pending;
            for (int i = 0; i < 14 && first + i < game.QueueLength; i++)
            {
                bool hidden = game.Level.HiddenQueue && i >= game.Level.VisibleQueue;
                int color = game.ColorAt(first + i);
                float bob = Mathf.Sin(Now * 4 + (first + i) * 1.3f) * 3;
                var r = new Rect(30 + i * Step, QueueY + bob, 90, 90);
                Sprites.Survivor(r, first + i, hidden ? Color.gray : Art.Colors[color]);
                GUI.Label(new Rect(r.x + 20, r.y + 52, 50, 42), hidden ? "?" : Art.Symbols[color], style);
            }
        }

        /// <summary>A horda caminha da esquerda até a barricada dos sobreviventes.</summary>
        public void DrawHorde(Rect lane, GUIStyle style, string text)
        {
            int limit = game.Level.HordeLimit;
            float target = limit == 0 ? 0 : Mathf.Clamp01((float)game.Horde / limit);
            float delta = Mathf.Min(0.1f, Now - lastTime);
            lastTime = Now;
            horde = Mathf.MoveTowards(horde, target, delta * (target >= 1 ? 1.5f : 0.6f));

            Art.Panel(lane, new Color(0.18f, 0.15f, 0.2f));
            var fence = new Color(0.62f, 0.45f, 0.26f);
            for (int i = 0; i < 3; i++)
                Art.Panel(new Rect(lane.xMax - 62 + i * 18, lane.y + 14, 14, lane.height - 20), fence);
            Art.Panel(new Rect(lane.xMax - 72, lane.y + 40, 64, 14), fence);

            if (limit > 0)
            {
                float front = lane.x + 200 + horde * (lane.width - 370);
                for (int i = 4; i >= 0; i--)
                {
                    float bob = Mathf.Sin(Now * 3 + i * 2) * 4;
                    Sprites.Zombie(new Rect(front - i * 46, lane.y + 8 + (i % 2) * 14 + bob, 105, 105), i, Now);
                }
            }
            var caption = new Rect(lane.x + lane.width / 2 - 170, lane.y - 4, 340, 44);
            Art.Panel(caption, new Color(0, 0, 0, 0.65f));
            GUI.Label(caption, text, style);
        }
    }
}
