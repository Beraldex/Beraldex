using System;
using System.IO;
using System.Linq;
using System.Text;
using FugaLotada.Core;

/// <summary>Ferramentas das regiões: a tabela de carros por fase e a conferência das missões especiais.</summary>
static class Regioes
{
    /// <summary>Grava quantos carros cada fase tem, para o jogo somar sem montar mil tabuleiros.</summary>
    public static void SaveCars()
    {
        var counts = Enumerable.Range(1, LevelGenerator.LevelCount).AsParallel().AsOrdered().Select(n => LevelGenerator.Generate(n).Cars.Length).ToArray();
        var text = new StringBuilder("namespace FugaLotada.Core\n{\n    /// <summary>Carros de cada fase, um caractere por fase ('0' = nenhum). Gerada por: dotnet run --project ferramentas -- carros</summary>\n    public static class CarTable\n    {\n        const string Counts =\n");
        for (int i = 0; i < counts.Length; i += 100)
            text.Append("            \"" + string.Concat(counts.Skip(i).Take(100).Select(c => (char)('0' + c))).Replace("\\", "\\\\") + "\"" + (i + 100 < counts.Length ? " +\n" : ";\n"));
        text.Append("        public static int Of(int level) => Counts[level - 1] - '0';\n    }\n}\n");
        File.WriteAllText("unity/Assets/_Game/Scripts/Core/CarTable.cs", text.ToString());
        Console.WriteLine($"{counts.Sum()} carros, de {counts.Min()} a {counts.Max()}");
    }

    /// <summary>Tamanho, regras e dificuldade de cada missão especial.</summary>
    public static void Missions(string only = null, int shifts = 1)
    {
        foreach (Special s in Enum.GetValues(typeof(Special)))
        for (int shift = 0; shift < shifts; shift++)
        {
            if (only != null && s.ToString() != only) continue;
            Level l;
            try { l = SpecialMission.Build(s, shift); } catch (InvalidOperationException) { Console.WriteLine($"{s} {shift}: sem solução"); continue; }
            string rules = string.Join(" ", new[] { l.HiddenQueue ? "escuro" + l.VisibleQueue : "", l.GateUntil > 0 ? "portao" + l.GateUntil : "", l.SlotOpensAt > 0 ? "vaga" + l.SlotOpensAt : "", l.ThunderEvery > 0 ? "trovao" + l.ThunderEvery : "",
                "chaves" + l.Cars.Count(c => c.KeyCarId >= 0), "zumbis" + l.Cars.Count(c => c.ZombieUntil > 0), "alarmes" + l.Cars.Count(c => c.AlarmAt > 0), "misterio" + l.Cars.Count(c => c.Mystery) }.Where(x => x != "" && !x.EndsWith("s0") && x != "misterio0"));
            var r = new[] { "fila", "atento", "uma", "duas" };
            Console.WriteLine($"{(int)s,2} {s,-12} {shift,2} {l.Width}x{l.Height} carros {l.Cars.Length,2} vagas {l.Slots} par {l.Par} horda {l.HordeLimit,2} {rules,-44} " + Dificuldade.Quick(l));
        }
    }

    public static void Events()
    {
        for (int n = 9; n <= 100; n++) Console.WriteLine($"{n} {string.Join("+", LevelGenerator.ChallengesOf(n))} {LevelGenerator.MixOf(n)} {(LevelGenerator.IsMega(n) ? "gigante" : "")} {(LevelGenerator.IsNarrow(n) ? "3 vagas" : "")}");
    }
}
