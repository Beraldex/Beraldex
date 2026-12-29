using System.Collections.Generic;

namespace FugaLotada.Core
{
    public enum Language { En, PtBr, Es }

    /// <summary>Tabela de textos do protótipo (ordem: inglês, português, espanhol).</summary>
    public static class Texts
    {
        static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            { "level",     new[] { "Level {0}", "Fase {0}", "Nivel {0}" } },
            { "horde",     new[] { "Horde {0}/{1}", "Horda {0}/{1}", "Horda {0}/{1}" } },
            { "no_horde",  new[] { "No horde yet", "Ainda sem horda", "Aún sin horda" } },
            { "queue",     new[] { "Survivors left: {0}", "Sobreviventes: {0}", "Supervivientes: {0}" } },
            { "tap_hint",  new[] { "Tap a car with a clear way out", "Toque num carro com saída livre", "Toca un auto con la salida libre" } },
            { "blocked",   new[] { "Honk! The noise draws zombies", "Bi-bi! O barulho atrai zumbis", "¡Piii! El ruido atrae zombis" } },
            { "no_slot",   new[] { "No free spot", "Não há vaga livre", "No hay lugar libre" } },
            { "undo",      new[] { "Undo", "Desfazer", "Deshacer" } },
            { "extra",     new[] { "Extra spot", "Vaga extra", "Lugar extra" } },
            { "restart",   new[] { "Restart", "Reiniciar", "Reiniciar" } },
            { "next",      new[] { "Next level", "Próxima fase", "Siguiente nivel" } },
            { "won",       new[] { "Everyone escaped!", "Todos escaparam!", "¡Todos escaparon!" } },
            { "lost_jam",  new[] { "The parking spots jammed", "As vagas travaram", "Los lugares se atascaron" } },
            { "lost_horde",new[] { "The horde arrived!", "A horda chegou!", "¡Llegó la horda!" } },
            { "locked",    new[] { "Locked! Get the key car out first", "Trancado! Tire antes o carro da chave", "¡Cerrado! Saca antes el auto de la llave" } },
            { "zombie",    new[] { "A zombie holds it. Move {0} more car(s)", "Um zumbi segura. Tire mais {0} carro(s)", "Un zombi lo sujeta. Saca {0} auto(s) más" } },
            { "call",      new[] { "Shout", "Chamar", "Llamar" } },
            { "play",      new[] { "Play", "Jogar", "Jugar" } },
            { "levels",    new[] { "Levels", "Fases", "Niveles" } },
            { "menu",      new[] { "Menu", "Menu", "Menú" } },
            { "back",      new[] { "Back", "Voltar", "Volver" } },
            { "sound_on",  new[] { "Sound: on", "Som: ligado", "Sonido: sí" } },
            { "sound_off", new[] { "Sound: off", "Som: desligado", "Sonido: no" } },
            { "title",     new[] { "Packed Escape", "Fuga Lotada", "Escape Repleto" } },
            { "ad",        new[] { "Ad (simulated)", "Anúncio (simulado)", "Anuncio (simulado)" } },
            { "ad_close",  new[] { "Cancel", "Cancelar", "Cancelar" } },
            { "tut_1",     new[] { "Tap a car whose arrow points to a clear way. Survivors board cars of their color.", "Toque num carro com a saída livre. Cada sobrevivente entra num carro da sua cor.", "Toca un auto con la salida libre. Cada superviviente sube a un auto de su color." } },
            { "tut_2",     new[] { "There are only 4 spots. Watch the colors in the queue before choosing.", "São só 4 vagas. Olhe as cores da fila antes de escolher.", "Solo hay 4 lugares. Mira los colores de la fila antes de elegir." } },
            { "tut_horde", new[] { "Noise draws the horde: blocked cars honk, and cars waiting empty rumble.", "Barulho atrai a horda: carro bloqueado buzina, e carro esperando vazio ronca.", "El ruido atrae a la horda: un auto bloqueado pita y uno que espera vacío ruge." } },
            { "tut_hidden",new[] { "It is dark: you only see the colors of the first survivors.", "Está escuro: você só vê a cor dos primeiros da fila.", "Está oscuro: solo ves el color de los primeros de la fila." } },
            { "tut_lock",  new[] { "Locked cars only leave after the car holding their key.", "Carro trancado só sai depois do carro que tem a chave.", "Un auto cerrado solo sale después del que tiene su llave." } },
            { "tut_zombie",new[] { "A zombie grabs a car. It lets go after enough cars leave.", "Um zumbi agarra um carro. Ele solta depois que alguns carros saem.", "Un zombi agarra un auto. Lo suelta cuando salen algunos autos." } },
            { "no_ad",     new[] { "No ad available right now", "Anúncio indisponível agora", "No hay anuncios ahora" } },
            { "privacy",   new[] { "Ad privacy", "Privacidade dos anúncios", "Privacidad de anuncios" } },
            { "hard", new[] { "HARD", "DIFÍCIL", "DIFÍCIL" } },
            { "refuge", new[] { "Refuge", "Refúgio", "Refugio" } },
            { "rescued", new[] { "Survivors rescued: {0}", "Sobreviventes resgatados: {0}", "Supervivientes rescatados: {0}" } },
            { "next_build", new[] { "Next: {0} at {1}", "Próxima: {0} com {1}", "Siguiente: {0} con {1}" } },
            { "refuge_done", new[] { "The refuge is complete!", "O refúgio está completo!", "¡El refugio está completo!" } },
            { "built", new[] { "New in the refuge: {0}", "Novo no refúgio: {0}", "Nuevo en el refugio: {0}" } },
            { "daily", new[] { "Daily gift: +{0}", "Prêmio diário: +{0}", "Premio diario: +{0}" } },
            { "streak", new[] { "Win streak: {0}", "Vitórias seguidas: {0}", "Victorias seguidas: {0}" } },
            { "streak_bonus", new[] { "Streak bonus: +{0}", "Bônus de sequência: +{0}", "Bono de racha: +{0}" } },
            { "saved", new[] { "{0} survivors saved", "{0} sobreviventes salvos", "{0} supervivientes a salvo" } },
            { "replay", new[] { "Play again", "Jogar de novo", "Jugar otra vez" } },
            { "b0", new[] { "Barricade", "Barricada", "Barricada" } },
            { "b1", new[] { "Tent", "Barraca", "Carpa" } },
            { "b2", new[] { "Campfire", "Fogueira", "Fogata" } },
            { "b3", new[] { "Water well", "Poço", "Pozo" } },
            { "b4", new[] { "Vegetable garden", "Horta", "Huerta" } },
            { "b5", new[] { "Watchtower", "Torre de vigia", "Torre de vigilancia" } },
            { "b6", new[] { "House", "Casa", "Casa" } },
            { "b7", new[] { "Generator", "Gerador", "Generador" } },
            { "b8", new[] { "Clinic", "Enfermaria", "Enfermería" } },
            { "b9", new[] { "School", "Escola", "Escuela" } },
            { "b10", new[] { "Radio antenna", "Antena de rádio", "Antena de radio" } },
            { "b11", new[] { "Fountain", "Fonte", "Fuente" } },
            { "tut_mystery", new[] { "Cars marked ? only show their color when their way out is clear.", "Carros com ? só mostram a cor quando a saída fica livre.", "Los autos con ? solo muestran su color cuando la salida queda libre." } },
            { "tut_narrow", new[] { "Tight lot: this level has only 3 spots.", "Aperto: esta fase tem só 3 vagas.", "Poco espacio: este nivel solo tiene 3 lugares." } },
            { "tut_big", new[] { "The parking lot got bigger.", "O estacionamento ficou maior.", "El estacionamiento es más grande." } },
            { "tut_night", new[] { "Deep night: you only see the first 3 colors in the queue.", "Noite fechada: você só vê as 3 primeiras cores da fila.", "Noche cerrada: solo ves los 3 primeros colores de la fila." } },
            { "ok",        new[] { "OK", "Entendi", "Entendido" } },
        };

        public static IEnumerable<string> Keys => Table.Keys;

        public static string Get(Language language, string key, params object[] args)
        {
            var text = Table[key][(int)language];
            return args.Length == 0 ? text : string.Format(text, args);
        }
    }
}
