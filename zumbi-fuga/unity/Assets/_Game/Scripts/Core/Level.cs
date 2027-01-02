namespace FugaLotada.Core
{
    public enum Mix { Normal, Buses, Small }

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
        /// <summary>A última vaga fica interditada até este número de carros terem saído. 0 = todas abertas.</summary>
        public int SlotOpensAt;
        /// <summary>Lado do estacionamento fechado por um portão até GateUntil carros terem saído. GateUntil 0 = sem portão.</summary>
        public Direction GateSide;
        public int GateUntil;
        /// <summary>A cada tantos carros um trovão abafa o barulho da jogada. 0 = sem tempestade.</summary>
        public int ThunderEvery;
        /// <summary>Estacionamento gigante: mais carros e mais vagas.</summary>
        public bool Mega;
        /// <summary>Só ônibus e vans, ou só carros pequenos.</summary>
        public Mix Mix;
        /// <summary>Barulho da solução conhecida; ficar nele vale 3 estrelas.</summary>
        public int Par;
        /// <summary>Fase difícil: mais apertada e com recompensa em dobro.</summary>
        public bool Hard;
        /// <summary>Uma ordem de toques que vence a fase.</summary>
        public int[] Solution;
        /// <summary>A ambulância da missão especial, ou -1.</summary>
        public int Ambulance = -1;
        /// <summary>Carro marcado na missão do Max, ou -1. É só um desenho.</summary>
        public int Marked = -1;
        /// <summary>Lugar na fila de quem a missão procura, ou -1. A pessoa continua com a mesma cor e a mesma vez.</summary>
        public int Guest = -1;
        /// <summary>Lugares na fila de um grupo procurado (uma família, por exemplo), ou null. Só muda o desenho.</summary>
        public int[] Group;
        /// <summary>Carros com um sinal por cima, ou null. Só muda o desenho.</summary>
        public int[] Flagged;
    }
}
