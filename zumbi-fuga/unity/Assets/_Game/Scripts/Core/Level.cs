namespace FugaLotada.Core
{
    public sealed class Level
    {
        public int Number;
        public int Width, Height;
        public Car[] Cars;
        /// <summary>Cor de cada sobrevivente, na ordem da fila.</summary>
        public int[] Queue;
        /// <summary>A horda chega ao atingir este valor. 0 = fase sem horda.</summary>
        public int HordeLimit;
        /// <summary>Só os primeiros da fila mostram a cor.</summary>
        public bool HiddenQueue;
        /// <summary>Quantos da fila mostram a cor quando ela está escondida.</summary>
        public int VisibleQueue = 5;
        /// <summary>Vagas de embarque da fase.</summary>
        public int Slots = GameState.BaseSlots;
        /// <summary>Barulho da solução conhecida; ficar nele vale 3 estrelas.</summary>
        public int Par;
        /// <summary>Fase difícil: mais apertada e com recompensa em dobro.</summary>
        public bool Hard;
        /// <summary>Uma ordem de toques que vence a fase.</summary>
        public int[] Solution;
    }
}
