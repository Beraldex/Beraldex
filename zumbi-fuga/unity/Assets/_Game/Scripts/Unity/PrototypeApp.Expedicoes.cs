using System;
using System.Collections.Generic;
using FugaLotada.Core;
using UnityEngine;

namespace FugaLotada.Game
{
    /// <summary>Expedições, melhorias e treinos: as fichas do refúgio que dão motivo para voltar. As regras ficam em Core/Expeditions.cs.</summary>
    public sealed partial class PrototypeApp
    {
        float nextTick;
        bool tellAfter;   // depois de receber a expedição na chegada, a próxima cena pode se contar
        static readonly Color Note = new Color(1, .88f, .6f);

        /// <summary>Uma vez por segundo, enquanto o menu ou o refúgio estão abertos: a expedição pode ter voltado.</summary>
        void TickRefuge()
        {
            if (Time.unscaledTime < nextTick || screen != Screens.Menu && screen != Screens.Refuge) return;
            nextTick = Time.unscaledTime + 1;
            if (progress.TripOut) RefreshMarks();
        }

        long TrustedNow() => online != null ? new DateTimeOffset(DateTime.SpecifyKind(online.ServerNow, DateTimeKind.Utc)).ToUnixTimeSeconds()
            : DateTimeOffset.UtcNow.ToUnixTimeSeconds()
#if HONK_DEMO
            + PlayerPrefs.GetInt("demoAhead", 0)
#endif
            ;

        string Span(int seconds)
        {
            if (seconds < 60) return T("t_sec", Mathf.Max(1, seconds));
            int minutes = Mathf.CeilToInt(seconds / 60f);
            if (minutes < 60) return T("t_min", minutes);
            return T("t_hour", minutes / 60) + (minutes % 60 > 0 ? " " + T("t_min", minutes % 60) : "");
        }

        /// <summary>O que a expedição traz, igual antes de enviar e na volta.</summary>
        string Promise(TripPlan p)
        {
            var parts = new List<string>();
            if (p.Gain == Gain.Upgrade) parts.Add(T("g_upgrade"));
            else if (p.Gain == Gain.Item && p.Item >= 0) parts.Add("1 " + T("item" + p.Item));
            else if (p.Gain == Gain.Supply) parts.Add(T("g_supply"));
            else if (p.Gain == Gain.Post) parts.Add(T("g_post"));
            else if (p.Gain == Gain.Copter) parts.Add(T("g_copter", progress.CopterParts + 1, RefugeConfig.CopterParts));
            if (p.Food > 0) parts.Add(T("g_food", p.Food));
            return string.Join(" + ", parts);
        }

        static string GainIcon(TripPlan p) => p.Gain == Gain.Item ? ItemIcons[Mathf.Max(0, p.Item)] : p.Gain == Gain.Supply ? "caixa"
            : p.Gain == Gain.Upgrade ? "engrenagem" : p.Gain == Gain.Post ? "onibus" : p.Gain == Gain.Copter ? "estrela" : "comida";

        /// <summary>Retratos de quem vai; sem morador especial, vão voluntários.</summary>
        void Team(Rect r, TripPlan p)
        {
            float x = r.x;
            bool any = false;
            for (int i = 0; i < 6; i++)
                if (p.Goes((Resident)i)) { any = true; Picture(new Rect(x, r.y, r.height, r.height), i, 0); x += r.height + 8; }
            if (!any) { Icon(new Rect(x, r.y + 6, r.height - 12, r.height - 12), "pessoa", Soft); Text(new Rect(x + r.height, r.y, r.width - r.height, r.height), T("trip_team"), new GUIStyle(tiny) { alignment = TextAnchor.MiddleLeft }, Soft); }
        }

        /// <summary>Tempo que falta, no alto do refúgio, enquanto a equipe está fora.</summary>
        void DrawTripChip()
        {
            if (!progress.TripOut) return;
            Icon(new Rect(28, 28, 58, 58), "onibus", Orange);
            Text(new Rect(94, 24, 190, 66), progress.TripBack ? T("trip_get") : Span(progress.TripLeft), new GUIStyle(label) { alignment = TextAnchor.MiddleLeft, fontSize = 36, wordWrap = false });
            // O tempo também é atalho para a ficha da expedição.
            if (sheet == Sheet.None && GUI.Button(new Rect(20, 20, 280, 74), GUIContent.none, GUIStyle.none)) OpenSheet(progress.TripBack ? Sheet.Back : Sheet.Trips);
        }

        void DrawTrips(float bottom)
        {
            var left = new GUIStyle(small) { alignment = TextAnchor.MiddleLeft };
            if (progress.TripOut)
            {
                var trip = progress.CurrentTrip;
                var road = Frame(bottom, 560);
                Text(new Rect(road.x + 30, road.y + 14, road.width - 250, 90), T("trips"), new GUIStyle(title) { fontSize = 72, alignment = TextAnchor.MiddleLeft }, Orange);
                CloseButton(road);
                Text(new Rect(road.x + 40, road.y + 115, road.width - 80, 60), T("trip_out", T("tn" + (int)trip.To)), label);
                Team(new Rect(road.x + 40, road.y + 185, 520, 100), trip);
                Bar(new Rect(road.x + 40, road.y + 305, road.width - 80, 26), progress.TripDone, Orange);
                Text(new Rect(road.x + 40, road.y + 338, road.width - 80, 56), T("trip_left", Span(progress.TripLeft)), label, Note);
                Text(new Rect(road.x + 40, road.y + 398, road.width - 80, 80), Promise(trip), small);
                Text(new Rect(road.x + 40, road.y + 480, road.width - 80, 60), T("trip_play"), small, Soft);
                if (progress.TripBack) OpenSheet(Sheet.Back);
                return;
            }

            const float row = 196, closed = 96;
            float size = 300;
            foreach (Trip t in Enum.GetValues(typeof(Trip))) size += progress.TripSeen(t) ? row : t == Trip.Outpost ? 0 : closed;
            var box = Frame(bottom, size);
            Text(new Rect(box.x + 30, box.y + 14, box.width - 250, 90), T("trips"), new GUIStyle(title) { fontSize = 72, alignment = TextAnchor.MiddleLeft }, Orange);
            CloseButton(box);
            Text(new Rect(box.x + 30, box.y + 102, box.width - 60, 84), T(progress.TripsMade == 0 ? "trip_demo" : "trip_none"), small, Note);
            float y = box.y + 192;
            foreach (Trip t in Enum.GetValues(typeof(Trip)))
            {
                bool open = progress.TripSeen(t);
                var r = new Rect(box.x + 20, y, box.width - 40, (open ? row : closed) - 10);
                y += open ? row : t == Trip.Outpost ? 0 : closed;
                if (t == Trip.Outpost && !open) continue;
                Slab(r, new Color(.12f, .15f, .19f, 1));
                if (!open)
                {
                    Icon(new Rect(r.x + 22, r.y + 15, 56, 56), "cadeado", Soft);
                    Text(new Rect(r.x + 100, r.y, r.width - 120, r.height), T("trip_locked", RefugeConfig.TripTower[(int)t]), left, Soft);
                    continue;
                }
                var plan = progress.PlanTrip(t);
                bool can = progress.CanSend(t);
                Icon(new Rect(r.x + 18, r.y + 18, 84, 84), GainIcon(plan));
                Text(new Rect(r.x + 122, r.y + 6, 420, 54), T("tn" + (int)t), new GUIStyle(label) { alignment = TextAnchor.MiddleLeft }, Orange);
                Text(new Rect(r.x + 122, r.y + 56, 560, 44), Span(plan.Seconds) + "  -  " + (plan.Cost == 0 ? T("trip_free") : T("trip_cost", plan.Cost)), new GUIStyle(left) { wordWrap = false }, can ? Soft : new Color(1, .55f, .45f));
                Text(new Rect(r.x + 122, r.y + 98, 560, 84), Promise(plan), left);
                Team(new Rect(r.xMax - 262, r.y + 14, 250, 62), plan);
                bool old = GUI.enabled;
                GUI.enabled = old && can;
                bool hit = Button(new Rect(r.xMax - 262, r.y + 86, 246, 88), T("trip_send"), new GUIStyle(action) { fontSize = 46 });
                GUI.enabled = old;
                if (hit) { SendTrip(t); return; }
            }
            Text(new Rect(box.x + 30, y, box.width - 60, 96), progress.Food == 0 ? T("trip_short") : T("trip_store", progress.Food), small, Soft);
        }

        void SendTrip(Trip t)
        {
            if (!progress.Send(t)) return;
            PlayerPrefs.Save();
            Toast(T("trip_gone", Span(progress.TripLeft)));
            RebuildRefuge();
            OpenSheet(Sheet.Trips);
        }

        /// <summary>A volta: o que terminou e um botão só.</summary>
        void DrawBack(float bottom)
        {
            var trip = progress.CurrentTrip;
            var box = Frame(bottom, 520);
            Text(new Rect(box.x + 20, box.y + 16, box.width - 40, 90), T("trip_back"), new GUIStyle(title) { fontSize = 76 }, Orange);
            Text(new Rect(box.x + 30, box.y + 106, box.width - 60, 56), T("trip_from", T("tn" + (int)trip.To)), small);
            int team = 0;
            for (int i = 0; i < 6; i++) if (trip.Goes((Resident)i)) team++;
            Team(new Rect(box.center.x - (team == 0 ? 160 : team * 59), box.y + 172, 420, 110), trip);
            Icon(new Rect(box.x + 60, box.y + 296, 84, 84), GainIcon(trip));
            Text(new Rect(box.x + 160, box.y + 290, box.width - 220, 96), Promise(trip), label, Good);
            if (Button(new Rect(box.center.x - 230, box.yMax - 125, 460, 105), T("trip_get"), action)) EndTrip();
        }

        void EndTrip()
        {
            if (!progress.TripBack) return;
            bool part = progress.CurrentTrip.Gain == Gain.Copter;
            var got = progress.Receive();
            PlayerPrefs.Save();
            sheet = Sheet.None;
            RebuildRefuge();
            sfx.Play("moeda");
            Toast(part && progress.Copter ? T("g_copter_done") : got.Any ? T("city_got", Contents(got)) : T("trip_back"));
            if (tellAfter) { tellAfter = false; TellNext(); }
        }

        // ---------------------------------------------------------------- melhorias

        void OfferUpgrade(Upgrade u)
        {
            if (!progress.UpgradeOpen(u)) return;
            Offer(T("up_open", progress.UpgradeLevel(u), RefugeConfig.UpgradeLevels), () => OpenSheet(Sheet.Upgrade, (int)u), progress.CanUpgrade(u));
        }

        void DrawUpgrade(float bottom)
        {
            var u = (Upgrade)sheetOf;
            int level = progress.UpgradeLevel(u);
            bool full = progress.UpgradeFull(u), can = progress.CanUpgrade(u);
            var box = Frame(bottom, full ? 420 : 610);
            Picture(new Rect(box.x + 24, box.y + 24, 230, 230), u == Upgrade.Workshop ? 0 : -1, Progress.UpgradePlace[sheetOf]);
            CloseButton(box);
            Text(new Rect(box.x + 275, box.y + 20, box.width - 490, 100), T("up_title", T("un" + sheetOf), full ? level : level + 1), new GUIStyle(title) { fontSize = 58, alignment = TextAnchor.MiddleLeft }, Orange);
            Text(new Rect(box.x + 275, box.y + 124, box.width - 305, 140), T("ue" + sheetOf + "_" + Mathf.Min(level, 2), RefugeConfig.GardenRoom), new GUIStyle(small) { alignment = TextAnchor.UpperLeft });
            for (int i = 0; i < RefugeConfig.UpgradeLevels; i++)
                Icon(Around(new Vector2(box.center.x + (i - 1) * 90, box.y + 305), 66), i < level ? "estrela" : "estrela_vazia");
            if (full) { Text(new Rect(box.x + 30, box.y + 345, box.width - 60, 60), T("up_full", level), small, Good); return; }
            int wait = progress.UpgradeWait, food = progress.UpgradeFood(u);
            Text(new Rect(box.x + 30, box.y + 348, box.width - 60, 50), T("up_cost", food, progress.Food), small, progress.Food >= food ? Color.white : new Color(1, .55f, .45f));
            Text(new Rect(box.x + 30, box.y + 398, box.width - 60, 80), wait > 0 ? T("up_wait", wait) : T("up_ready"), small, wait > 0 ? Note : Good);
            bool old = GUI.enabled;
            GUI.enabled = old && can;
            bool hit = Button(new Rect(box.center.x - 230, box.yMax - 125, 460, 105), T("up_do"), action);
            GUI.enabled = old;
            if (!hit || !progress.Improve(u, level)) return;
            PlayerPrefs.Save();
            sheet = Sheet.None;
            RebuildRefuge();
            sfx.Play("vitoria");
            Toast(T("up_done", T("un" + (int)u), level + 1));
            refuge.Celebrate(Progress.UpgradePlace[(int)u]);
        }

        // ---------------------------------------------------------------- treinos

        void DrawTraining(float bottom)
        {
            var list = Known();
            var box = Frame(bottom, 240 + list.Count * 150);
            Text(new Rect(box.x + 30, box.y + 14, box.width - 250, 90), T("train"), new GUIStyle(title) { fontSize = 60, alignment = TextAnchor.MiddleLeft }, Orange);
            CloseButton(box);
            Text(new Rect(box.x + 30, box.y + 108, box.width - 60, 100), T("train_info"), small, Note);
            for (int i = 0; i < list.Count; i++)
            {
                int r = (int)list[i];
                float y = box.y + 220 + i * 150;
                Picture(new Rect(box.x + 24, y, 130, 130), r, 0);
                Text(new Rect(box.x + 172, y, 400, 52), T("rn" + r), new GUIStyle(label) { alignment = TextAnchor.MiddleLeft });
                Text(new Rect(box.x + 172, y + 50, 490, 86), TrainingGift(r), new GUIStyle(small) { fontSize = 33, alignment = TextAnchor.UpperLeft }, Soft);
                if (progress.Trained(list[i])) { Icon(new Rect(box.xMax - 290, y + 38, 54, 54), "visto"); Text(new Rect(box.xMax - 230, y + 20, 200, 90), T("train_done"), small, Good); }
                else if (Button(new Rect(box.xMax - 300, y + 14, 270, 100), T("train_go"), new GUIStyle(action) { fontSize = 44 })) { OpenSheet(Sheet.Mission, (int)Progress.TrainingOf(list[i])); return; }
            }
        }

        string TrainingGift(int r) => r == (int)Resident.Max ? T("tb_max") : T("tb_guide", T("rn" + r), Mathf.RoundToInt(RefugeConfig.TrainedSpeed * 100));

        List<Resident> Known()
        {
            var list = new List<Resident>();
            foreach (Resident r in Enum.GetValues(typeof(Resident))) if (progress.Met(r)) list.Add(r);
            return list;
        }

        // ---------------------------------------------------------------- nomes das missões

        /// <summary>Os treinos dividem o mesmo texto, com o nome do morador.</summary>
        string MissionText(string kind, Special s) => Progress.IsTraining(s) ? T(kind + "_t", T("rn" + (s - Special.TrainNando))) : T(kind + (int)s);

        /// <summary>Quem aparece na apresentação, ou -1 para mostrar a construção.</summary>
        static int Hero(Special s) => s == Special.Ambulance ? 0 : s == Special.Max ? 5 : s == Special.Escort ? 3 : Progress.IsTraining(s) ? s - Special.TrainNando : -1;

        /// <summary>As cenas de cada morador, para rever.</summary>
        static readonly Scene[][] Memories =
        {
            new[] { Scene.Nando, Scene.Ambulance }, new[] { Scene.Helena, Scene.HelenaCamp }, new[] { Scene.Joao },
            new[] { Scene.Marcos }, new[] { Scene.Sofia, Scene.SofiaRadio }, new[] { Scene.Max, Scene.MaxFamily }
        };
        int replay;
    }
}
