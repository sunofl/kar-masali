using System.Globalization;

namespace KisMasali
{
    // Use Windows' display language, independently of the user's number/date formats.
    internal static class Strings
    {
        private sealed class Copy
        {
            internal string Language, Settings, Paused, Intro, EnableGround, PlowHint,
                WaitForPlow, Full, NoSurface, NotEnough, PickSpot, Place, MeltHint, WaveHint;
            internal string Snowfall, Windows, Ground, Rate, Measuring, Auto, Build, BuildHint,
                Plow, Pause, Resume, Exit;
            internal string AutoPlow, Off, Next, Plowing, GroundOff, Seconds, Minutes;
            internal string[] Levels;
        }

        private static readonly Copy Text = ForLanguage(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);

        internal static string Language { get { return Text.Language; } }
        internal static string Title { get { return Language == "tr" ? "Kar Masalı" : "Snow Tale"; } }
        internal static string Settings { get { return Text.Settings; } }
        internal static string Paused { get { return Text.Paused; } }
        internal static string Intro { get { return Text.Intro; } }
        internal static string EnableGround { get { return Text.EnableGround; } }
        internal static string PlowHint { get { return Text.PlowHint; } }
        internal static string WaitForPlow { get { return Text.WaitForPlow; } }
        internal static string Full { get { return Text.Full; } }
        internal static string NoSurface { get { return Text.NoSurface; } }
        internal static string NotEnough { get { return Text.NotEnough; } }
        internal static string PickSpot { get { return Text.PickSpot; } }
        internal static string Place { get { return Text.Place; } }
        internal static string MeltHint { get { return Text.MeltHint; } }
        internal static string WaveHint { get { return Text.WaveHint; } }

        internal static string Snowfall { get { return Text.Snowfall; } }
        internal static string Level(int density) { return Text.Levels[density]; }
        internal static string Windows { get { return Text.Windows; } }
        internal static string Ground { get { return Text.Ground; } }
        internal static string Rate { get { return Text.Rate; } }
        internal static string Build { get { return Text.Build; } }
        internal static string BuildHint { get { return Text.BuildHint; } }
        internal static string Plow { get { return Text.Plow; } }
        internal static string AutoPlow { get { return Text.AutoPlow; } }
        internal static string PlowInterval(int seconds)
        {
            return seconds < 60 ? seconds + " " + Text.Seconds : (seconds / 60) + " " + Text.Minutes;
        }

        internal static string PlowStatus(bool enabled, bool ground, bool paused, int remaining)
        {
            if (!enabled) return Text.Off;
            if (paused) return Text.Paused;
            if (!ground) return Text.GroundOff;
            if (remaining < 0) return Text.Plowing;
            return Text.Next + " " + (remaining / 60) + ":" + (remaining % 60).ToString("00");
        }
        internal static string Pause { get { return Text.Pause; } }
        internal static string Resume { get { return Text.Resume; } }
        internal static string Exit { get { return Text.Exit; } }

        internal static string LiveRate(int fps)
        {
            if (fps < 0) return Text.Measuring;
            string prefix = Language == "tr" ? "Anlık " : Language == "en" ? "Live " : "";
            return prefix + fps + " FPS";
        }

        internal static string TargetRate(int limit, int hz)
        {
            string value = limit == 0 ? Text.Auto : limit + " FPS";
            if (hz > 0) value += " · " + hz + (Language == "ru" ? " Гц" : " Hz");
            return value;
        }

        private static Copy ForLanguage(string code)
        {
            switch (code)
            {
                case "tr": return new Copy {
                    Language = "tr", Settings = "Ayarlar", Paused = "Duraklatıldı",
                    AutoPlow = "Otomatik küreme", Off = "Kapalı", Next = "Kalan", Plowing = "Küreniyor",
                    GroundOff = "Birikme kapalı", Seconds = "sn", Minutes = "dk",
                    Snowfall = "Kar yağışı", Levels = new[] { "Hafif", "Orta", "Yoğun" },
                    Windows = "Pencerelerde biriksin", Ground = "Görev çubuğunda biriksin",
                    Rate = "Kare hızı", Measuring = "Ölçülüyor…", Auto = "Otomatik",
                    Build = "Kardan adam yap", BuildHint = "Ardından bir kar yığınına tıkla.",
                    Plow = "Karı küre", Pause = "Duraklat", Resume = "Devam et", Exit = "Çıkış",
                    Intro = "Karı küremek için sol tık  •  Kardan adam için sağ tık",
                    EnableGround = "Önce görev çubuğunda kar birikmesini aç.",
                    PlowHint = "Sol tıkla küre  •  Sağ tıkla menüyü aç",
                    WaitForPlow = "Küreme bitince karın birikmesini bekle.",
                    Full = "Yer açmak için bir kardan adama sağ tıkla.",
                    NoSurface = "Kar birikmesini aç veya bir pencereyi aşağı taşı.",
                    NotEnough = "Yeterli yer veya kar yok. Biraz bekleyip tekrar dene.",
                    PickSpot = "Turkuaz çizginin üzerine gel  •  İptal için Esc",
                    Place = "Yerleştirmek için tıkla  •  İptal için Esc",
                    MeltHint = "Kardan adama sağ tıklarsan kara dönüşür.",
                    WaveHint = "Sol tıkla selamla  •  Sağ tıkla kara dönüştür"
                };
                case "de": return new Copy {
                    Language = "de", Settings = "Einstellungen", Paused = "Pausiert",
                    AutoPlow = "Autom. Räumen", Off = "Aus", Next = "Noch", Plowing = "Räumt…",
                    GroundOff = "Taskleiste aus", Seconds = "s", Minutes = "Min.",
                    Snowfall = "Schneefall", Levels = new[] { "Leicht", "Mittel", "Stark" },
                    Windows = "Schnee auf Fenstern", Ground = "Schnee auf der Taskleiste",
                    Rate = "Bildrate", Measuring = "Messung…", Auto = "Auto",
                    Build = "Schneemann bauen", BuildHint = "Klicke dann auf einen Schneehaufen.",
                    Plow = "Räumen", Pause = "Pause", Resume = "Weiter", Exit = "Beenden",
                    Intro = "Linksklick zum Räumen  •  Rechtsklick für einen Schneemann",
                    EnableGround = "Aktiviere zuerst Schnee auf der Taskleiste.",
                    PlowHint = "Linksklick zum Räumen  •  Rechtsklick fürs Menü",
                    WaitForPlow = "Warte, bis nach dem Räumen wieder Schnee liegt.",
                    Full = "Klicke mit rechts auf einen Schneemann, um Platz zu machen.",
                    NoSurface = "Aktiviere den Schnee oder ziehe ein Fenster nach unten.",
                    NotEnough = "Zu wenig Platz oder Schnee. Versuch es gleich noch mal.",
                    PickSpot = "Zeige auf die türkise Linie  •  Esc zum Abbrechen",
                    Place = "Klicke zum Platzieren  •  Esc zum Abbrechen",
                    MeltHint = "Ein Rechtsklick verwandelt den Schneemann wieder in Schnee.",
                    WaveHint = "Linksklick zum Winken  •  Rechtsklick für Schnee"
                };
                case "es": return new Copy {
                    Language = "es", Settings = "Ajustes", Paused = "En pausa",
                    AutoPlow = "Limpieza auto.", Off = "Desactivada", Next = "Faltan", Plowing = "Limpiando…",
                    GroundOff = "Barra desactivada", Seconds = "s", Minutes = "min",
                    Snowfall = "Nevada", Levels = new[] { "Ligera", "Moderada", "Intensa" },
                    Windows = "Nieve en las ventanas", Ground = "Nieve en la barra de tareas",
                    Rate = "Fotogramas/s", Measuring = "Midiendo…", Auto = "Auto",
                    Build = "Hacer un muñeco de nieve", BuildHint = "Luego haz clic en un montón de nieve.",
                    Plow = "Despejar", Pause = "Pausar", Resume = "Reanudar", Exit = "Salir",
                    Intro = "Clic izquierdo para quitar nieve  •  Clic derecho para hacer un muñeco",
                    EnableGround = "Primero activa la nieve en la barra de tareas.",
                    PlowHint = "Clic izquierdo para quitar nieve  •  Clic derecho para abrir el menú",
                    WaitForPlow = "Espera a que se acumule nieve tras el paso del quitanieves.",
                    Full = "Haz clic derecho en un muñeco para hacer sitio.",
                    NoSurface = "Activa la acumulación de nieve o baja una ventana.",
                    NotEnough = "Falta espacio o nieve. Inténtalo de nuevo en un momento.",
                    PickSpot = "Apunta a la línea turquesa  •  Esc para cancelar",
                    Place = "Haz clic para colocarlo  •  Esc para cancelar",
                    MeltHint = "Haz clic derecho en el muñeco para devolverlo a la nieve.",
                    WaveHint = "Clic izquierdo para saludar  •  Clic derecho para deshacerlo"
                };
                case "fr": return new Copy {
                    Language = "fr", Settings = "Paramètres", Paused = "En pause",
                    AutoPlow = "Déneigement auto", Off = "Désactivé", Next = "Dans", Plowing = "En cours…",
                    GroundOff = "Barre désactivée", Seconds = "s", Minutes = "min",
                    Snowfall = "Chute de neige", Levels = new[] { "Faible", "Modérée", "Forte" },
                    Windows = "Neige sur les fenêtres", Ground = "Neige sur la barre des tâches",
                    Rate = "Images/s", Measuring = "Mesure…", Auto = "Auto",
                    Build = "Faire un bonhomme de neige", BuildHint = "Clique ensuite sur un tas de neige.",
                    Plow = "Déneiger", Pause = "Pause", Resume = "Reprendre", Exit = "Quitter",
                    Intro = "Clic gauche pour déneiger  •  Clic droit pour faire un bonhomme de neige",
                    EnableGround = "Active d’abord la neige sur la barre des tâches.",
                    PlowHint = "Clic gauche pour déneiger  •  Clic droit pour ouvrir le menu",
                    WaitForPlow = "Attends que la neige revienne après le passage du chasse-neige.",
                    Full = "Fais un clic droit sur un bonhomme de neige pour faire de la place.",
                    NoSurface = "Active l’accumulation de neige ou déplace une fenêtre vers le bas.",
                    NotEnough = "Il manque de la place ou de la neige. Réessaie dans un instant.",
                    PickSpot = "Pointe la ligne turquoise  •  Échap pour annuler",
                    Place = "Clique pour le placer  •  Échap pour annuler",
                    MeltHint = "Un clic droit transforme le bonhomme en tas de neige.",
                    WaveHint = "Clic gauche pour saluer  •  Clic droit pour le défaire"
                };
                case "pt": return new Copy {
                    Language = "pt", Settings = "Configurações", Paused = "Em pausa",
                    AutoPlow = "Limpeza auto.", Off = "Desativada", Next = "Faltam", Plowing = "Limpando…",
                    GroundOff = "Barra desativada", Seconds = "s", Minutes = "min",
                    Snowfall = "Neve", Levels = new[] { "Leve", "Moderada", "Intensa" },
                    Windows = "Neve nas janelas", Ground = "Neve na barra de tarefas",
                    Rate = "Quadros/s", Measuring = "Medindo…", Auto = "Auto",
                    Build = "Fazer um boneco de neve", BuildHint = "Depois, clique num monte de neve.",
                    Plow = "Limpar", Pause = "Pausar", Resume = "Retomar", Exit = "Sair",
                    Intro = "Clique esquerdo para limpar  •  Clique direito para fazer um boneco",
                    EnableGround = "Ative primeiro a neve na barra de tarefas.",
                    PlowHint = "Clique esquerdo para limpar  •  Clique direito para abrir o menu",
                    WaitForPlow = "Aguarde a neve voltar a acumular após a limpeza.",
                    Full = "Clique com o botão direito num boneco para liberar espaço.",
                    NoSurface = "Ative o acúmulo de neve ou mova uma janela para baixo.",
                    NotEnough = "Falta espaço ou neve. Tente novamente em instantes.",
                    PickSpot = "Aponte para a linha turquesa  •  Esc para cancelar",
                    Place = "Clique para posicionar  •  Esc para cancelar",
                    MeltHint = "Clique com o botão direito no boneco para transformá-lo em neve.",
                    WaveHint = "Clique esquerdo para acenar  •  Clique direito para desfazer"
                };
                case "it": return new Copy {
                    Language = "it", Settings = "Impostazioni", Paused = "In pausa",
                    AutoPlow = "Pulizia automatica", Off = "Disattivata", Next = "Tra", Plowing = "In corso…",
                    GroundOff = "Barra disattivata", Seconds = "s", Minutes = "min",
                    Snowfall = "Nevicata", Levels = new[] { "Leggera", "Moderata", "Intensa" },
                    Windows = "Neve sulle finestre", Ground = "Neve sulla barra delle applicazioni",
                    Rate = "Frame rate", Measuring = "Calcolo…", Auto = "Auto",
                    Build = "Crea un pupazzo di neve", BuildHint = "Poi fai clic su un mucchio di neve.",
                    Plow = "Spala", Pause = "Pausa", Resume = "Riprendi", Exit = "Esci",
                    Intro = "Clic sinistro per spalare  •  Clic destro per creare un pupazzo",
                    EnableGround = "Prima attiva la neve sulla barra delle applicazioni.",
                    PlowHint = "Clic sinistro per spalare  •  Clic destro per aprire il menu",
                    WaitForPlow = "Aspetta che la neve si accumuli dopo il passaggio dello spazzaneve.",
                    Full = "Fai clic destro su un pupazzo per liberare spazio.",
                    NoSurface = "Attiva l’accumulo di neve o sposta una finestra più in basso.",
                    NotEnough = "Non c’è abbastanza spazio o neve. Riprova tra poco.",
                    PickSpot = "Punta alla linea turchese  •  Esc per annullare",
                    Place = "Fai clic per posizionarlo  •  Esc per annullare",
                    MeltHint = "Fai clic destro sul pupazzo per trasformarlo di nuovo in neve.",
                    WaveHint = "Clic sinistro per salutare  •  Clic destro per disfare il pupazzo"
                };
                case "ru": return new Copy {
                    Language = "ru", Settings = "Настройки", Paused = "Пауза",
                    AutoPlow = "Автоуборка", Off = "Выключена", Next = "Через", Plowing = "Уборка…",
                    GroundOff = "Панель выкл.", Seconds = "с", Minutes = "мин",
                    Snowfall = "Снегопад", Levels = new[] { "Слабый", "Средний", "Сильный" },
                    Windows = "Снег на окнах", Ground = "Снег на панели задач",
                    Rate = "Частота", Measuring = "Замер…", Auto = "Авто",
                    Build = "Слепить снеговика", BuildHint = "Затем нажми на сугроб.",
                    Plow = "Убрать", Pause = "Пауза", Resume = "Снять паузу", Exit = "Выход",
                    Intro = "Левый клик убирает снег  •  Правый открывает меню снеговика",
                    EnableGround = "Сначала включи снег на панели задач.",
                    PlowHint = "Левый клик убирает снег  •  Правый открывает меню",
                    WaitForPlow = "Подожди, пока после уборки снова накопится снег.",
                    Full = "Нажми на снеговика правой кнопкой, чтобы освободить место.",
                    NoSurface = "Включи накопление снега или перемести окно ниже.",
                    NotEnough = "Мало места или снега. Попробуй чуть позже.",
                    PickSpot = "Наведи курсор на бирюзовую линию  •  Esc для отмены",
                    Place = "Нажми, чтобы поставить снеговика  •  Esc для отмены",
                    MeltHint = "Нажми правой кнопкой на снеговика, и он станет сугробом.",
                    WaveHint = "Левый клик — помахать  •  Правый — превратить в снег"
                };
                default: return new Copy {
                    Language = "en", Settings = "Settings", Paused = "Paused",
                    AutoPlow = "Auto plow", Off = "Off", Next = "Next in", Plowing = "Plowing…",
                    GroundOff = "Taskbar snow off", Seconds = "sec", Minutes = "min",
                    Snowfall = "Snowfall", Levels = new[] { "Light", "Medium", "Heavy" },
                    Windows = "Let snow pile up on windows", Ground = "Let snow pile up on the taskbar",
                    Rate = "Frame rate", Measuring = "Measuring…", Auto = "Auto",
                    Build = "Build a snowman", BuildHint = "Then click a pile of snow.",
                    Plow = "Plow snow", Pause = "Pause", Resume = "Resume", Exit = "Exit",
                    Intro = "Left-click to plow  •  Right-click for the snowman menu",
                    EnableGround = "Turn on snow on the taskbar first.",
                    PlowHint = "Left-click to plow  •  Right-click for the menu",
                    WaitForPlow = "Wait for snow to pile up again after the plow passes.",
                    Full = "Right-click a snowman to make room.",
                    NoSurface = "Turn on snow buildup or move a window down.",
                    NotEnough = "Not enough room or snow. Try again in a moment.",
                    PickSpot = "Point to the turquoise line  •  Esc to cancel",
                    Place = "Click to place the snowman  •  Esc to cancel",
                    MeltHint = "Right-click the snowman to turn it back into snow.",
                    WaveHint = "Left-click to wave  •  Right-click to turn back into snow"
                };
            }
        }
    }
}
