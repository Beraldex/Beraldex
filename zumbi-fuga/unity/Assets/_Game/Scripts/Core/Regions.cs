using System;
using System.Collections.Generic;

namespace FugaLotada.Core
{
    /// <summary>O que um marco oferece depois de pronto, além do que muda no cenário.</summary>
    public enum Feature { None, Choice, Missions, Projects, Mural, Photo, Vehicles, Demo, Trips, Trophies, Joint, Countdown, Ending }
    /// <summary>Escolhas de aparência. Os números são guardados no progresso: acrescente só no fim (cabem 15).</summary>
    public enum Pick { Facade, Square, Garden, Paint, Light, Escort, Greenhouse, Gear, Gate, Clock, Crest, Finale }
    /// <summary>Ajuda prática de um marco. Nenhuma muda fases, pontos, semanal, desafio ou revanche.</summary>
    public enum Perk { None, Pantry, Recycling, Outpost, Storage, Shield, Calls }
    /// <summary>A forma da obra no cenário.</summary>
    public enum Shape
    {
        Street, House, Plaza, Garden, Hall, Stop, Party, Yard, Shop, Recycle, Convoy, Power, Showroom, Factory,
        Command, Garage, Corridor, Training, Helipad, Outpost, Parade, Lab, Sensors, Greenhouse, Weather, Silence, Simulation, Workshop, Archive, Observatory,
        Avenue, Gate, Bridge, Transport, Lights, Trophies, Grid, Rescue, Ring, Old, Library, Park, Railway, Train, Museum, CityHall, Square, Countdown, Monument
    }
    /// <summary>Quem conta a cena. Os seis primeiros seguem a ordem de Resident.</summary>
    public enum Voice { Nando, Helena, Joao, Marcos, Sofia, Max, Ines, Jade, Iris, Dalva, Otto }

    /// <summary>Um marco do mapa. No é o número permanente dele no progresso e nos textos (mk, mb, mc); não reaproveite.</summary>
    public sealed class Mark
    {
        public int No, Level;
        public string Id;
        public Shape Shape;
        public Feature Feature;
        public Pick Pick;
        public Perk Perk;
        public Voice Voice;
        public Special[] Missions = Array.Empty<Special>();
    }

    /// <summary>Um trabalho que anda com vitórias novas. No é permanente.</summary>
    public sealed class Project
    {
        public int No, Need;
        public string Id;
        public Project(int no, string id, int need) { No = no; Id = id; Need = need; }
    }

    /// <summary>Uma região da cidade, com o intervalo de fases que a constrói. No é permanente.</summary>
    public sealed class Region
    {
        public int No, From, To, Version = 1;
        public string Id;
        public Mark[] Marks = Array.Empty<Mark>();
        public Project[] Projects = Array.Empty<Project>();
        /// <summary>O marco que abre os trabalhos desta região, ou null.</summary>
        public Mark Projector => Array.Find(Marks, m => m.Feature == Feature.Projects);
    }

    /// <summary>A cidade inteira, da fase 1 à 1.000. Tudo o que é obra, aviso ou novidade sai daqui.</summary>
    public static class Regions
    {
        static Mark M(int no, int level, string id, Shape shape, Voice voice, Feature feature = Feature.None, Perk perk = Perk.None, Pick pick = 0, params Special[] missions) =>
            new Mark { No = no, Level = level, Id = id, Shape = shape, Voice = voice, Feature = feature, Perk = perk, Pick = pick, Missions = missions };

        public static readonly Region[] All =
        {
            // As doze construções do primeiro assentamento continuam ligadas à população, em Progress.Buildings.
            new Region { No = 1, Id = "camp", From = 1, To = 80 },
            new Region { No = 2, Id = "homes", From = 81, To = 150, Marks = new[]
            {
                M(0, 81, "homes.street", Shape.Street, Voice.Ines),
                M(1, 90, "homes.house", Shape.House, Voice.Ines, Feature.Choice, pick: Pick.Facade),
                M(2, 100, "homes.square", Shape.Plaza, Voice.Ines, Feature.Choice, pick: Pick.Square),
                M(3, 110, "homes.garden", Shape.Garden, Voice.Joao, Feature.Choice, Perk.Pantry, Pick.Garden),
                M(4, 125, "homes.center", Shape.Hall, Voice.Ines, Feature.Mural),
                M(5, 140, "homes.stop", Shape.Stop, Voice.Marcos, Feature.Missions, missions: Special.Families),
                M(6, 150, "homes.party", Shape.Party, Voice.Ines, Feature.Photo)
            } },
            new Region { No = 3, Id = "factory", From = 151, To = 250, Projects = new[] { new Project(0, "car.truck", 20), new Project(1, "car.bus", 20), new Project(2, "car.loader", 20), new Project(3, "car.patrol", 20) }, Marks = new[]
            {
                M(7, 151, "factory.yard", Shape.Yard, Voice.Nando, Feature.Projects),
                M(8, 165, "factory.paint", Shape.Shop, Voice.Jade, Feature.Choice, pick: Pick.Paint),
                M(9, 180, "factory.recycle", Shape.Recycle, Voice.Jade, Feature.None, Perk.Recycling),
                M(10, 200, "factory.convoy", Shape.Convoy, Voice.Nando, Feature.Missions, missions: Special.Convoy),
                M(11, 220, "factory.power", Shape.Power, Voice.Nando, Feature.Choice, pick: Pick.Light),
                M(12, 235, "factory.show", Shape.Showroom, Voice.Jade, Feature.Vehicles),
                M(13, 250, "factory.line", Shape.Factory, Voice.Nando)
            } },
            new Region { No = 4, Id = "base", From = 251, To = 400, Marks = new[]
            {
                M(14, 251, "base.command", Shape.Command, Voice.Marcos, Feature.Missions, missions: new[] { Special.RouteHill, Special.RouteRiver }),
                M(15, 275, "base.garage", Shape.Garage, Voice.Iris, Feature.Choice, pick: Pick.Escort),
                M(16, 300, "base.corridor", Shape.Corridor, Voice.Marcos, Feature.Missions, missions: Special.Corridor),
                M(17, 325, "base.training", Shape.Training, Voice.Iris, Feature.Missions, missions: new[] { Special.DrillKeys, Special.DrillSpots, Special.DrillAlarm }),
                M(18, 350, "base.helipad", Shape.Helipad, Voice.Marcos),
                M(19, 375, "base.outpost", Shape.Outpost, Voice.Iris, Feature.Trips, Perk.Outpost),
                M(20, 400, "base.parade", Shape.Parade, Voice.Marcos, Feature.Missions, missions: Special.LastPass)
            } },
            new Region { No = 5, Id = "lab", From = 401, To = 600, Marks = new[]
            {
                M(21, 401, "lab.lab", Shape.Lab, Voice.Sofia, Feature.Missions, missions: new[]
                    { Special.Noise1, Special.Noise2, Special.Noise3, Special.Space1, Special.Space2, Special.Space3, Special.Sight1, Special.Sight2, Special.Sight3 }),
                M(22, 425, "lab.sensors", Shape.Sensors, Voice.Sofia, Feature.Demo),
                M(23, 450, "lab.greenhouse", Shape.Greenhouse, Voice.Helena, Feature.Choice, Perk.Storage, Pick.Greenhouse),
                M(24, 475, "lab.weather", Shape.Weather, Voice.Sofia, Feature.Missions, missions: Special.Thunder),
                M(25, 500, "lab.silence", Shape.Silence, Voice.Helena, Feature.Missions, missions: Special.Silence),
                M(26, 525, "lab.simulation", Shape.Simulation, Voice.Sofia, Feature.Missions, missions: new[] { Special.Sim1, Special.Sim2, Special.Sim3 }),
                M(27, 550, "lab.workshop", Shape.Workshop, Voice.Sofia, Feature.Choice, pick: Pick.Gear),
                M(28, 575, "lab.archive", Shape.Archive, Voice.Helena, Feature.Mural),
                M(29, 600, "lab.observatory", Shape.Observatory, Voice.Sofia)
            } },
            new Region { No = 6, Id = "walls", From = 601, To = 800, Projects = new[] { new Project(4, "line.sun", 30), new Project(5, "line.river", 30), new Project(6, "line.ring", 30) }, Marks = new[]
            {
                M(30, 601, "walls.avenue", Shape.Avenue, Voice.Dalva),
                M(31, 625, "walls.gate", Shape.Gate, Voice.Marcos, Feature.Choice, pick: Pick.Gate),
                M(32, 650, "walls.bridge", Shape.Bridge, Voice.Dalva),
                M(33, 675, "walls.transport", Shape.Transport, Voice.Dalva, Feature.Projects, Perk.Shield),
                M(34, 700, "walls.lights", Shape.Lights, Voice.Sofia, Feature.Missions, missions: Special.Night),
                M(35, 725, "walls.trophies", Shape.Trophies, Voice.Dalva, Feature.Trophies),
                M(36, 750, "walls.grid", Shape.Grid, Voice.Nando, Feature.Choice, pick: Pick.Clock),
                M(37, 775, "walls.rescue", Shape.Rescue, Voice.Marcos, Feature.Joint, missions: Special.Joint),
                M(38, 800, "walls.ring", Shape.Ring, Voice.Dalva)
            } },
            new Region { No = 7, Id = "heart", From = 801, To = 1000, Projects = new[] { new Project(7, "hope.theater", 40), new Project(8, "hope.market", 40), new Project(9, "hope.school", 40) }, Marks = new[]
            {
                M(39, 801, "heart.old", Shape.Old, Voice.Otto, Feature.Projects),
                M(40, 825, "heart.library", Shape.Library, Voice.Otto, Feature.Mural, Perk.Calls),
                M(41, 850, "heart.park", Shape.Park, Voice.Max),
                M(42, 875, "heart.railway", Shape.Railway, Voice.Dalva),
                M(43, 900, "heart.train", Shape.Train, Voice.Otto, Feature.Missions, missions: Special.Rail),
                M(44, 925, "heart.museum", Shape.Museum, Voice.Nando, Feature.Vehicles),
                M(45, 950, "heart.hall", Shape.CityHall, Voice.Otto, Feature.Choice, pick: Pick.Crest),
                M(46, 975, "heart.square", Shape.Square, Voice.Iris),
                M(47, 990, "heart.countdown", Shape.Countdown, Voice.Otto, Feature.Countdown),
                M(48, 1000, "heart.monument", Shape.Monument, Voice.Ines, Feature.Ending, pick: Pick.Finale)
            } }
        };

        /// <summary>Quantas opções cada escolha tem.</summary>
        public const int Options = 3;

        static Mark[] marks;
        /// <summary>Todos os marcos, na ordem do número permanente.</summary>
        public static Mark[] Marks
        {
            get
            {
                if (marks != null) return marks;
                var all = new List<Mark>();
                foreach (var r in All) all.AddRange(r.Marks);
                all.Sort((a, b) => a.No - b.No);
                return marks = all.ToArray();
            }
        }

        public static Region Of(int level) => Array.Find(All, r => level <= r.To) ?? All[All.Length - 1];
        public static Region Of(Mark mark) => Of(mark.Level);
        public static Mark Of(Special s) => Array.Find(Marks, m => Array.IndexOf(m.Missions, s) >= 0);
        public static Mark Of(Pick p) => Array.Find(Marks, m => (m.Feature == Feature.Choice || m.Feature == Feature.Ending) && m.Pick == p);
        public static Mark Of(Perk p) => Array.Find(Marks, m => m.Perk == p);

        /// <summary>A pequena novidade de cada dez fases, quando não há um marco maior no mesmo número.</summary>
        public enum NewsKind { Object, Talk, Photo }
        public static bool NewsAt(int level, out NewsKind kind, out int index)
        {
            kind = 0; index = 0;
            if (level <= All[0].To || level % 10 != 0 || level > LevelGenerator.LevelCount) return false;
            var region = Of(level);
            int n = -1;
            for (int l = region.From / 10 * 10 + 10; l <= level; l += 10) if (!Array.Exists(region.Marks, m => m.Level == l)) n++;
            if (Array.Exists(region.Marks, m => m.Level == level)) return false;
            kind = (NewsKind)(n % 3);
            index = n / 3;
            return true;
        }

        /// <summary>Procura erros na tabela: lacunas, sobreposições, números repetidos e referências que não existem.</summary>
        public static List<string> Check()
        {
            var bad = new List<string>();
            var ids = new HashSet<string>();
            var numbers = new HashSet<int>();
            var levels = new HashSet<int>();
            var projects = new HashSet<int>();
            var picks = new HashSet<Pick>();
            var missions = new HashSet<Special>();
            int next = 1;
            for (int i = 0; i < All.Length; i++)
            {
                var r = All[i];
                if (r.No != i + 1) bad.Add(r.Id + ": número fora de ordem");
                if (!ids.Add(r.Id)) bad.Add(r.Id + ": repetido");
                if (r.From != next || r.To < r.From) bad.Add(r.Id + ": intervalo começa em " + r.From + " e deveria ser " + next);
                next = r.To + 1;
                int last = 0;
                foreach (var m in r.Marks)
                {
                    if (!ids.Add(m.Id) || !m.Id.StartsWith(r.Id + ".")) bad.Add(m.Id + ": nome repetido ou de outra região");
                    if (!numbers.Add(m.No)) bad.Add(m.Id + ": número repetido");
                    if (!levels.Add(m.Level) || m.Level <= last || m.Level < r.From || m.Level > r.To) bad.Add(m.Id + ": fase " + m.Level + " repetida, fora de ordem ou fora da região");
                    last = m.Level;
                    if ((m.Feature == Feature.Choice || m.Feature == Feature.Ending) && !picks.Add(m.Pick)) bad.Add(m.Id + ": escolha repetida");
                    if ((m.Feature == Feature.Missions || m.Feature == Feature.Joint) != m.Missions.Length > 0) bad.Add(m.Id + ": missões não combinam com a função");
                    foreach (var s in m.Missions) if (!Progress.IsDistrict(s) || !Enum.IsDefined(typeof(Special), s) || !missions.Add(s)) bad.Add(m.Id + ": missão " + s + " inválida ou repetida");
                }
                foreach (var p in r.Projects) if (!ids.Add(p.Id) || !projects.Add(p.No) || p.Need <= 0) bad.Add(p.Id + ": trabalho repetido ou vazio");
                if (r.Projects.Length > 0 != (r.Projector != null)) bad.Add(r.Id + ": trabalhos sem marco que os abra");
                int need = 0;
                foreach (var p in r.Projects) need += p.Need;
                if (r.Projector != null && need > r.To - r.Projector.Level + 1) bad.Add(r.Id + ": os trabalhos não cabem na região");
            }
            if (next != LevelGenerator.LevelCount + 1) bad.Add("a última região termina em " + (next - 1));
            foreach (Special s in Enum.GetValues(typeof(Special))) if (Progress.IsDistrict(s) && !missions.Contains(s)) bad.Add(s + ": missão sem marco");
            foreach (Pick p in Enum.GetValues(typeof(Pick))) if (!picks.Contains(p)) bad.Add(p + ": escolha sem marco");
            for (int i = 0; i < numbers.Count; i++) if (!numbers.Contains(i)) bad.Add("falta o marco número " + i);
            return bad;
        }
    }
}
