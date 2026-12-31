using System.Collections.Generic;

namespace FugaLotada.Core
{
    public enum Direction { Up, Right, Down, Left }

    public readonly struct Cell
    {
        public readonly int X, Y; // Y cresce para baixo
        public Cell(int x, int y) { X = x; Y = y; }
    }

    public sealed class Car
    {
        public int Id;
        public int Color;
        public int Capacity;
        public int Length;
        public Cell Head;
        public Direction Facing;
        /// <summary>Carro que precisa sair antes (tem a chave). -1 = destrancado.</summary>
        public int KeyCarId = -1;
        /// <summary>Um zumbi segura o carro até este número de carros terem saído.</summary>
        public int ZombieUntil;
        /// <summary>A cor só aparece quando a saída fica livre.</summary>
        public bool Mystery;
        /// <summary>Alarme: dispara se o carro ainda estiver aqui quando este número de carros tiver saído. 0 = sem alarme.</summary>
        public int AlarmAt;

        static readonly int[] Dx = { 0, 1, 0, -1 };
        static readonly int[] Dy = { -1, 0, 1, 0 };

        public IEnumerable<Cell> Cells()
        {
            for (int i = 0; i < Length; i++)
                yield return new Cell(Head.X - Dx[(int)Facing] * i, Head.Y - Dy[(int)Facing] * i);
        }

        /// <summary>Casas entre a frente do carro e a borda do estacionamento.</summary>
        public IEnumerable<Cell> ExitPath(int width, int height)
        {
            int x = Head.X + Dx[(int)Facing], y = Head.Y + Dy[(int)Facing];
            while (x >= 0 && x < width && y >= 0 && y < height)
            {
                yield return new Cell(x, y);
                x += Dx[(int)Facing];
                y += Dy[(int)Facing];
            }
        }
    }
}
