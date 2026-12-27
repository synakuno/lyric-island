using System.Globalization;
using BetterLyrics.Sdk.Models.SettingsSchema;

namespace LyricIsland;

/// <summary>
/// Textos del plugin. Van dentro del .dll porque los archivos Langs de BetterLyrics no distinguen bien
/// entre los dos chinos ni traducen las opciones de las listas.
/// </summary>
public static class Lang
{
    /// <summary>Orden de las columnas de todas las tablas.</summary>
    public static readonly string[] Codes = ["es", "en", "ja", "zh-Hans", "zh-Hant", "fr", "it", "ru", "de", "ko"];
    public const string Auto = "Auto";
    /// <summary>Opciones del ajuste de idioma: automático y el nombre de cada idioma en ese idioma.</summary>
    public static readonly string[] Names = ["Español", "English", "日本語", "简体中文", "繁體中文", "Français", "Italiano", "Русский", "Deutsch", "한국어"];

    private static volatile int _current = Detect(CultureInfo.CurrentUICulture.Name);
    public static string Code => Codes[_current];

    /// <summary>Elige el idioma según el ajuste; en automático, el de BetterLyrics.</summary>
    public static void Use(string setting)
    {
        var index = Array.IndexOf(Names, setting);
        _current = index >= 0 ? index : Detect(CultureInfo.CurrentUICulture.Name);
    }

    /// <summary>Columna para un código como «es-ES» o «zh-TW». Si el idioma no está traducido, inglés.</summary>
    public static int Detect(string culture)
    {
        var parts = culture.Split('-', '_');
        if (parts[0].Equals("zh", StringComparison.OrdinalIgnoreCase))
            return parts.Any(p => p.ToUpperInvariant() is "HANT" or "TW" or "HK" or "MO") ? 4 : 3;
        var index = Array.FindIndex(Codes, c => c.Equals(parts[0], StringComparison.OrdinalIgnoreCase));
        return index < 0 ? 1 : index;
    }

    public static string T(string key) => Texts.TryGetValue(key, out var row) ? row[_current] : key;

    /// <summary>Opción de una lista en el idioma actual. Las claves son los textos en español, que es lo que se guarda.</summary>
    public static string Choice(string value) => Choices.TryGetValue(Canonical(value), out var row) ? row[_current] : value;

    /// <summary>Clave de una opción guardada en cualquier idioma.</summary>
    public static string Canonical(string value)
    {
        if (Choices.ContainsKey(value)) return value;
        foreach (var (key, row) in Choices) if (row.Contains(value)) return key;
        return value;
    }

    /// <summary>Pone los ajustes que muestra BetterLyrics en el idioma actual.</summary>
    public static void Translate(Dictionary<string, SettingDef> settings)
    {
        foreach (var (key, setting) in settings)
        {
            if (Texts.ContainsKey(key)) setting.Header = T(key);
            setting.Description = Texts.ContainsKey(key + ".") ? T(key + ".") : "";
            if (setting is not ChoiceSettingDef choice) continue;
            choice.Options = choice.Options.Select(Choice).ToList();
            choice.Value = Choice(choice.Value?.ToString() ?? "");
        }
    }

    internal static readonly Dictionary<string, string[]> Choices = new()
    {
        ["Notch"] = ["Notch", "Notch", "ノッチ", "刘海", "瀏海", "Encoche", "Notch", "Чёлка", "Notch", "노치"],
        ["Píldora"] = ["Píldora", "Pill", "ピル", "胶囊", "膠囊", "Pilule", "Pillola", "Капсула", "Pille", "알약"],
        ["Abrir al pasar el ratón"] = ["Abrir al pasar el ratón", "Open on hover", "マウスを重ねて開く", "鼠标悬停时展开", "滑鼠停留時展開", "Ouvrir au survol", "Apri al passaggio del mouse", "Открывать при наведении", "Bei Mauszeiger öffnen", "마우스를 올리면 열기"],
        ["Abrir al hacer clic"] = ["Abrir al hacer clic", "Open on click", "クリックで開く", "点击时展开", "點擊時展開", "Ouvrir au clic", "Apri con un clic", "Открывать по щелчку", "Bei Klick öffnen", "클릭하면 열기"],
        ["Desactivada"] = ["Desactivada", "Off", "オフ", "关闭", "關閉", "Désactivée", "Disattivata", "Отключено", "Aus", "끄기"],
        ["Encima del japonés"] = ["Encima del japonés", "Above the Japanese", "日本語の上", "日语上方", "日文上方", "Au-dessus du japonais", "Sopra il giapponese", "Над японским текстом", "Über dem Japanischen", "일본어 위"],
        ["Debajo del japonés"] = ["Debajo del japonés", "Below the Japanese", "日本語の下", "日语下方", "日文下方", "Sous le japonais", "Sotto il giapponese", "Под японским текстом", "Unter dem Japanischen", "일본어 아래"],
        ["Derecha"] = ["Derecha", "Right", "右", "右侧", "右側", "À droite", "A destra", "Справа", "Rechts", "오른쪽"],
        ["Izquierda"] = ["Izquierda", "Left", "左", "左侧", "左側", "À gauche", "A sinistra", "Слева", "Links", "왼쪽"],
        ["Oculta"] = ["Oculta", "Hidden", "非表示", "隐藏", "隱藏", "Masquée", "Nascosta", "Скрыта", "Ausgeblendet", "숨김"],
        ["Negrita"] = ["Negrita", "Bold", "太字", "粗体", "粗體", "Gras", "Grassetto", "Полужирный", "Fett", "굵게"],
        ["Seminegrita"] = ["Seminegrita", "Semibold", "中太", "半粗体", "半粗體", "Demi-gras", "Semigrassetto", "Средний", "Halbfett", "약간 굵게"]
    };

    // La clave acabada en punto es la descripción del ajuste.
    internal static readonly Dictionary<string, string[]> Texts = new()
    {
        ["About"] = ["Isla flotante de letras con karaoke, romaji y traducción. No reserva espacio de pantalla.", "Floating lyrics island with karaoke, romaji, and translation. It takes no space from your windows.", "カラオケ・ローマ字・翻訳に対応した、浮かぶ歌詞アイランド。画面の作業領域を占有しません。", "支持逐字卡拉OK、罗马音和翻译的悬浮歌词岛，不占用窗口空间。", "支援逐字卡拉OK、羅馬拼音與翻譯的懸浮歌詞島，不佔用視窗空間。", "Îlot de paroles flottant avec karaoké, rōmaji et traduction. Il n'occupe pas l'espace de vos fenêtres.", "Isola fluttuante dei testi con karaoke, rōmaji e traduzione. Non sottrae spazio alle finestre.", "Плавающий остров с текстом песни: караоке, ромадзи и перевод. Не занимает место окон.", "Schwebende Songtext-Insel mit Karaoke, Rōmaji und Übersetzung. Sie nimmt den Fenstern keinen Platz weg.", "가라오케, 로마자, 번역을 지원하는 플로팅 가사 아일랜드입니다. 창 공간을 차지하지 않습니다."],

        ["Language"] = ["Idioma", "Language", "言語", "语言", "語言", "Langue", "Lingua", "Язык", "Sprache", "언어"],
        ["Language."] = ["Auto: el de BetterLyrics. Esta página cambia de idioma al volver a abrirla.", "Auto: same as BetterLyrics. This page changes language when reopened.", "Auto：BetterLyrics と同じ言語。このページは開き直すと切り替わります。", "Auto：与 BetterLyrics 相同。重新打开此页面后语言才会切换。", "Auto：與 BetterLyrics 相同。重新開啟此頁面後語言才會切換。", "Auto : celle de BetterLyrics. Cette page change de langue à sa réouverture.", "Auto: quella di BetterLyrics. Questa pagina cambia lingua quando la riapri.", "Auto: как в BetterLyrics. Язык этой страницы сменится при повторном открытии.", "Auto: wie BetterLyrics. Diese Seite wechselt die Sprache beim nächsten Öffnen.", "Auto: BetterLyrics와 동일합니다. 이 페이지는 다시 열면 언어가 바뀝니다."],
        ["Shape"] = ["Forma", "Shape", "形", "形状", "形狀", "Forme", "Forma", "Форма", "Form", "모양"],
        ["Shape."] = ["Notch pegado al borde superior o píldora flotante.", "Notch attached to the top edge, or a floating pill.", "画面上端に付くノッチ、または浮かぶピル。", "贴在屏幕顶部的刘海，或悬浮的胶囊。", "貼在螢幕頂端的瀏海，或懸浮的膠囊。", "Encoche collée au bord supérieur ou pilule flottante.", "Notch attaccato al bordo superiore o pillola fluttuante.", "Чёлка у верхнего края экрана или плавающая капсула.", "Notch am oberen Bildschirmrand oder schwebende Pille.", "화면 위쪽에 붙는 노치 또는 떠 있는 알약 모양."],
        ["Interaction"] = ["Interacción", "Interaction", "操作", "交互方式", "互動方式", "Interaction", "Interazione", "Взаимодействие", "Interaktion", "상호작용"],
        ["Interaction."] = ["Con el ratón encima la isla se abre con los controles. Clic derecho o los tres puntos: ajustes rápidos.", "Hovering opens the island with its controls. Right-click or the three dots: quick settings.", "マウスを重ねるとコントロールが開きます。右クリックまたは「…」でクイック設定。", "鼠标悬停时展开并显示控制按钮。右键或点击三个点打开快捷设置。", "滑鼠停留時展開並顯示控制按鈕。按右鍵或點擊三個點開啟快速設定。", "Au survol, l'îlot s'ouvre avec les commandes. Clic droit ou trois points : réglages rapides.", "Al passaggio del mouse l'isola si apre con i controlli. Clic destro o tre puntini: impostazioni rapide.", "При наведении остров открывается с кнопками управления. Правый щелчок или три точки — быстрые настройки.", "Beim Überfahren öffnet sich die Insel mit der Steuerung. Rechtsklick oder drei Punkte: Schnelleinstellungen.", "마우스를 올리면 컨트롤이 열립니다. 오른쪽 클릭 또는 점 세 개: 빠른 설정."],
        ["WheelVolume"] = ["Rueda del ratón", "Mouse wheel", "マウスホイール", "鼠标滚轮", "滑鼠滾輪", "Molette de la souris", "Rotellina del mouse", "Колесо мыши", "Mausrad", "마우스 휠"],
        ["WheelVolume."] = ["Cambia el volumen de Windows con la isla abierta.", "Changes the Windows volume while the island is open.", "アイランドが開いているとき、Windows の音量を変更します。", "展开时用滚轮调节 Windows 音量。", "展開時用滾輪調整 Windows 音量。", "Règle le volume de Windows quand l'îlot est ouvert.", "Regola il volume di Windows quando l'isola è aperta.", "Меняет громкость Windows, когда остров открыт.", "Ändert die Windows-Lautstärke, solange die Insel geöffnet ist.", "아일랜드가 열려 있을 때 Windows 볼륨을 조절합니다."],
        ["ShowRomaji"] = ["Mostrar romaji", "Show romaji", "ローマ字を表示", "显示罗马音", "顯示羅馬拼音", "Afficher le rōmaji", "Mostra rōmaji", "Показывать ромадзи", "Rōmaji anzeigen", "로마자 표시"],
        ["ShowTranslation"] = ["Mostrar traducción", "Show translation", "翻訳を表示", "显示翻译", "顯示翻譯", "Afficher la traduction", "Mostra traduzione", "Показывать перевод", "Übersetzung anzeigen", "번역 표시"],
        ["RomajiPosition"] = ["Posición del romaji", "Romaji position", "ローマ字の位置", "罗马音位置", "羅馬拼音位置", "Position du rōmaji", "Posizione del rōmaji", "Положение ромадзи", "Position der Rōmaji", "로마자 위치"],
        ["Cover"] = ["Carátula", "Cover art", "ジャケット", "封面", "封面", "Pochette", "Copertina", "Обложка", "Cover", "앨범 아트"],
        ["Voices"] = ["Separar voces", "Separate voices", "歌い手を分ける", "区分歌手", "區分歌手", "Séparer les voix", "Separa le voci", "Разделять голоса", "Stimmen trennen", "보컬 구분"],
        ["Voices."] = ["Con varios cantantes en el .ttml, cada uno tiene su lado y su color.", "With several singers in the .ttml, each one gets a side and a color.", ".ttml に複数の歌い手がいる場合、それぞれに位置と色を割り当てます。", "当 .ttml 中有多位歌手时，每位歌手有各自的位置和颜色。", "當 .ttml 中有多位歌手時，每位歌手有各自的位置和顏色。", "Avec plusieurs interprètes dans le .ttml, chacun a son côté et sa couleur.", "Con più cantanti nel .ttml, ognuno ha il proprio lato e colore.", "Если в .ttml несколько исполнителей, у каждого своя сторона и цвет.", "Bei mehreren Sängern in der .ttml bekommt jeder eine eigene Seite und Farbe.", ".ttml에 가수가 여러 명이면 각각 위치와 색상을 가집니다."],
        ["VoiceNames"] = ["Mostrar el nombre al cambiar de voz", "Show the name when the singer changes", "歌い手が替わるとき名前を表示", "切换歌手时显示名字", "切換歌手時顯示名字", "Afficher le nom au changement de voix", "Mostra il nome al cambio di voce", "Показывать имя при смене голоса", "Namen bei Stimmwechsel anzeigen", "보컬이 바뀔 때 이름 표시"],
        ["SecondVoice"] = ["Segunda voz debajo", "Second voice below", "第二の声を下に表示", "第二人声显示在下方", "第二人聲顯示在下方", "Seconde voix en dessous", "Seconda voce sotto", "Второй голос снизу", "Zweite Stimme darunter", "두 번째 보컬을 아래에"],
        ["SecondVoice."] = ["Los coros y las voces que suenan a la vez que otra salen debajo y más pequeños.", "Backing vocals and simultaneous voices appear below, in a smaller size.", "コーラスや同時に歌う声を、下に小さく表示します。", "和声及同时演唱的人声以较小字号显示在下方。", "和聲及同時演唱的人聲以較小字級顯示在下方。", "Les chœurs et les voix simultanées s'affichent en dessous, en plus petit.", "I cori e le voci simultanee appaiono sotto, più piccoli.", "Бэк-вокал и одновременные голоса показываются снизу, мельче.", "Chöre und gleichzeitige Stimmen erscheinen kleiner darunter.", "코러스와 동시에 부르는 보컬은 아래에 작게 표시됩니다."],
        ["VoiceTint"] = ["Colorear también la letra", "Color the lyrics too", "歌詞にも色を付ける", "歌词也着色", "歌詞也著色", "Colorer aussi les paroles", "Colora anche il testo", "Окрашивать и текст", "Auch den Songtext einfärben", "가사에도 색 적용"],
        ["VoiceTint."] = ["Tiñe la parte cantada con el color de la voz.", "Tints the sung part with the singer's color.", "歌われた部分を歌い手の色で表示します。", "用歌手的颜色为已唱部分着色。", "用歌手的顏色為已唱部分著色。", "Teinte la partie chantée avec la couleur de la voix.", "Tinge la parte cantata con il colore della voce.", "Окрашивает спетую часть в цвет голоса.", "Färbt den gesungenen Teil in der Farbe der Stimme.", "부른 부분을 보컬 색상으로 물들입니다."],
        ["HideUnsung"] = ["Aparecer al cantar", "Appear when sung", "歌うと現れる", "唱到时出现", "唱到時出現", "Apparaître au chant", "Appari cantando", "Появление при пении", "Beim Singen einblenden", "부를 때 나타나기"],
        ["HideUnsung."] = ["Cada sílaba aparece cuando se canta. Desactivado: la línea se ve entera desde el principio, en gris.", "Each syllable appears when it is sung. Off: the whole line is visible from the start, in gray.", "音節ごとに、歌われた瞬間に現れます。オフ：行全体が最初から灰色で表示されます。", "每个音节在唱到时出现。关闭：整行从一开始就以灰色显示。", "每個音節在唱到時出現。關閉：整行從一開始就以灰色顯示。", "Chaque syllabe apparaît quand elle est chantée. Désactivé : la ligne entière est visible dès le début, en gris.", "Ogni sillaba appare quando viene cantata. Disattivato: la riga è visibile per intero fin dall'inizio, in grigio.", "Каждый слог появляется, когда его поют. Выключено: вся строка сразу видна серым.", "Jede Silbe erscheint, wenn sie gesungen wird. Aus: Die ganze Zeile ist von Anfang an grau sichtbar.", "음절이 불릴 때마다 나타납니다. 끄면 줄 전체가 처음부터 회색으로 보입니다."],
        ["Weight"] = ["Grosor de la letra", "Font weight", "文字の太さ", "字体粗细", "字體粗細", "Graisse du texte", "Spessore del testo", "Толщина шрифта", "Schriftstärke", "글자 굵기"],
        ["Lift"] = ["Elevar al cantar", "Lift when sung", "歌うと浮き上がる", "唱到时上浮", "唱到時上浮", "Soulever au chant", "Solleva cantando", "Подъём при пении", "Beim Singen anheben", "부를 때 떠오르기"],
        ["Lift."] = ["Cada sílaba sube un poco cuando se canta.", "Each syllable rises slightly when it is sung.", "歌われた音節が少し持ち上がります。", "唱到的音节会略微上浮。", "唱到的音節會略微上浮。", "Chaque syllabe monte légèrement quand elle est chantée.", "Ogni sillaba sale leggermente quando viene cantata.", "Каждый слог слегка приподнимается, когда его поют.", "Jede Silbe hebt sich beim Singen leicht an.", "음절이 불릴 때 살짝 올라갑니다."],
        ["Glow"] = ["Brillo en notas largas", "Glow on long notes", "長い音で光る", "长音发光", "長音發光", "Lueur sur les notes longues", "Bagliore sulle note lunghe", "Свечение на долгих нотах", "Leuchten bei langen Noten", "긴 음에서 빛나기"],
        ["Glow."] = ["Las sílabas sostenidas crecen un poco y resplandecen.", "Held syllables grow slightly and glow.", "伸ばした音節が少し大きくなって光ります。", "拖长的音节会略微放大并发光。", "拖長的音節會略微放大並發光。", "Les syllabes tenues grandissent un peu et brillent.", "Le sillabe tenute crescono un po' e brillano.", "Протяжные слоги немного увеличиваются и светятся.", "Gehaltene Silben werden etwas größer und leuchten.", "길게 부르는 음절이 조금 커지며 빛납니다."],
        ["GlowMs"] = ["Duración mínima para brillar (ms)", "Minimum duration to glow (ms)", "光る最短の長さ (ms)", "发光的最短时长 (ms)", "發光的最短時長 (ms)", "Durée minimale pour briller (ms)", "Durata minima per brillare (ms)", "Минимальная длительность для свечения (мс)", "Mindestdauer zum Leuchten (ms)", "빛나는 최소 길이 (ms)"],
        ["Scale"] = ["Tamaño (%)", "Size (%)", "サイズ (%)", "大小 (%)", "大小 (%)", "Taille (%)", "Dimensione (%)", "Размер (%)", "Größe (%)", "크기 (%)"],
        ["MaxWidth"] = ["Anchura máxima", "Maximum width", "最大幅", "最大宽度", "最大寬度", "Largeur maximale", "Larghezza massima", "Максимальная ширина", "Maximale Breite", "최대 너비"],
        ["MaxWidth."] = ["Las líneas más largas se encogen un poco y luego se desplazan.", "Longer lines shrink a little and then scroll.", "長い行は少し縮小し、それでも収まらなければスクロールします。", "较长的歌词行会先略微缩小，再滚动显示。", "較長的歌詞行會先略微縮小，再捲動顯示。", "Les lignes plus longues rétrécissent un peu, puis défilent.", "Le righe più lunghe si restringono un po' e poi scorrono.", "Более длинные строки немного сжимаются, а затем прокручиваются.", "Längere Zeilen werden etwas verkleinert und dann gescrollt.", "더 긴 줄은 조금 줄어든 뒤 스크롤됩니다."],
        ["MarginTop"] = ["Separación del borde superior", "Distance from the top edge", "上端からの距離", "与顶部的距离", "與頂端的距離", "Distance du bord supérieur", "Distanza dal bordo superiore", "Отступ от верхнего края", "Abstand vom oberen Rand", "위쪽 가장자리와의 간격"],
        ["MarginTop."] = ["Solo para la píldora.", "Pill only.", "ピルのみ。", "仅适用于胶囊。", "僅適用於膠囊。", "Uniquement pour la pilule.", "Solo per la pillola.", "Только для капсулы.", "Nur für die Pille.", "알약 모양에만 적용됩니다."],
        ["OffsetX"] = ["Desplazamiento horizontal", "Horizontal offset", "横方向の位置", "水平偏移", "水平位移", "Décalage horizontal", "Spostamento orizzontale", "Смещение по горизонтали", "Horizontaler Versatz", "가로 위치 조정"],
        ["OffsetX."] = ["Negativo: izquierda. Positivo: derecha.", "Negative: left. Positive: right.", "マイナス：左。プラス：右。", "负数向左，正数向右。", "負數向左，正數向右。", "Négatif : à gauche. Positif : à droite.", "Negativo: a sinistra. Positivo: a destra.", "Отрицательное — влево, положительное — вправо.", "Negativ: nach links. Positiv: nach rechts.", "음수: 왼쪽. 양수: 오른쪽."],
        ["Monitor"] = ["Monitor", "Monitor", "モニター", "显示器", "顯示器", "Écran", "Monitor", "Монитор", "Monitor", "모니터"],
        ["Monitor."] = ["0 es el principal; 1, 2, 3... los demás en el orden de Windows.", "0 is the main one; 1, 2, 3... follow the Windows order.", "0 はメイン。1、2、3…は Windows の順番です。", "0 为主显示器；1、2、3… 按 Windows 的顺序。", "0 為主顯示器；1、2、3… 依 Windows 的順序。", "0 est le principal ; 1, 2, 3... suivent l'ordre de Windows.", "0 è il principale; 1, 2, 3... seguono l'ordine di Windows.", "0 — основной; 1, 2, 3… — в порядке Windows.", "0 ist der Hauptmonitor; 1, 2, 3 ... folgen der Windows-Reihenfolge.", "0은 주 모니터, 1, 2, 3…은 Windows 순서입니다."],
        ["BackgroundOpacity"] = ["Opacidad del fondo (%)", "Background opacity (%)", "背景の不透明度 (%)", "背景不透明度 (%)", "背景不透明度 (%)", "Opacité du fond (%)", "Opacità dello sfondo (%)", "Непрозрачность фона (%)", "Deckkraft des Hintergrunds (%)", "배경 불투명도 (%)"],
        ["PreciseSync"] = ["Sincronía precisa con Apple Music", "Precise sync with Apple Music", "Apple Music との精密同期", "与 Apple Music 精确同步", "與 Apple Music 精確同步", "Synchronisation précise avec Apple Music", "Sincronia precisa con Apple Music", "Точная синхронизация с Apple Music", "Präzise Synchronisierung mit Apple Music", "Apple Music 정밀 동기화"],
        ["PreciseSync."] = ["Lee el contador de tiempo de su ventana, que debe estar abierta (puede quedar tapada, pero no minimizada).", "Reads the time counter in its window, which must be open (it can be covered, but not minimized).", "ウィンドウの再生時間を読み取ります。ウィンドウは開いたままにしてください（隠れていても可、最小化は不可）。", "读取其窗口中的时间计数。窗口必须打开（可以被遮挡，但不能最小化）。", "讀取其視窗中的時間計數。視窗必須開啟（可以被遮住，但不能最小化）。", "Lit le compteur de temps de sa fenêtre, qui doit être ouverte (elle peut être masquée, mais pas réduite).", "Legge il contatore del tempo nella sua finestra, che deve essere aperta (può essere coperta, ma non ridotta a icona).", "Считывает счётчик времени в его окне. Окно должно быть открыто (может быть перекрыто, но не свёрнуто).", "Liest die Zeitanzeige im Fenster von Apple Music. Es muss geöffnet sein (verdeckt ist möglich, minimiert nicht).", "Apple Music 창의 시간 표시를 읽습니다. 창이 열려 있어야 합니다(가려져도 되지만 최소화는 안 됩니다)."],
        ["OffsetMs"] = ["Desfase extra (ms)", "Extra offset (ms)", "追加のずれ補正 (ms)", "额外偏移 (ms)", "額外位移 (ms)", "Décalage supplémentaire (ms)", "Ritardo aggiuntivo (ms)", "Дополнительный сдвиг (мс)", "Zusätzlicher Versatz (ms)", "추가 오프셋 (ms)"],
        ["OffsetMs."] = ["Se suma al desfase de BetterLyrics. Positivo: adelanta la letra.", "Added to the BetterLyrics offset. Positive: lyrics appear earlier.", "BetterLyrics のオフセットに加算されます。プラス：歌詞が早くなります。", "与 BetterLyrics 的偏移相加。正数：歌词提前。", "與 BetterLyrics 的位移相加。正數：歌詞提前。", "S'ajoute au décalage de BetterLyrics. Positif : les paroles arrivent plus tôt.", "Si somma a quello di BetterLyrics. Positivo: il testo appare prima.", "Прибавляется к сдвигу BetterLyrics. Положительное значение: текст появляется раньше.", "Wird zum Versatz von BetterLyrics addiert. Positiv: Der Songtext erscheint früher.", "BetterLyrics 오프셋에 더해집니다. 양수: 가사가 더 일찍 나옵니다."],
        ["HideWhenPaused"] = ["Ocultar al pausar", "Hide when paused", "一時停止中は隠す", "暂停时隐藏", "暫停時隱藏", "Masquer en pause", "Nascondi in pausa", "Скрывать на паузе", "Bei Pause ausblenden", "일시정지 시 숨기기"],
        ["HideInFullscreen"] = ["Ocultar con apps a pantalla completa", "Hide with full-screen apps", "全画面アプリの使用中は隠す", "有全屏应用时隐藏", "有全螢幕應用程式時隱藏", "Masquer avec les applis en plein écran", "Nascondi con app a schermo intero", "Скрывать при полноэкранных приложениях", "Bei Vollbild-Apps ausblenden", "전체 화면 앱에서 숨기기"],
        ["ShowTitleWithoutLyrics"] = ["Mostrar título si no hay letra", "Show title when there are no lyrics", "歌詞がないとき曲名を表示", "没有歌词时显示标题", "沒有歌詞時顯示標題", "Afficher le titre sans paroles", "Mostra il titolo se non c'è testo", "Показывать название, если нет текста", "Titel anzeigen, wenn kein Songtext vorhanden ist", "가사가 없으면 제목 표시"],
        ["JapaneseFont"] = ["Fuente japonesa", "Japanese font", "日本語フォント", "日语字体", "日文字型", "Police japonaise", "Carattere giapponese", "Японский шрифт", "Japanische Schriftart", "일본어 글꼴"],
        ["JapaneseFont."] = ["Vacío: automática (Yu Gothic UI).", "Empty: automatic (Yu Gothic UI).", "空欄：自動（Yu Gothic UI）。", "留空：自动（Yu Gothic UI）。", "留空：自動（Yu Gothic UI）。", "Vide : automatique (Yu Gothic UI).", "Vuoto: automatico (Yu Gothic UI).", "Пусто: автоматически (Yu Gothic UI).", "Leer: automatisch (Yu Gothic UI).", "비워 두면 자동(Yu Gothic UI)."],
        ["LatinFont"] = ["Fuente latina", "Latin font", "欧文フォント", "西文字体", "西文字型", "Police latine", "Carattere latino", "Латинский шрифт", "Lateinische Schriftart", "라틴 문자 글꼴"],
        ["LatinFont."] = ["Vacío: automática (San Francisco si está instalada; si no, Segoe UI).", "Empty: automatic (San Francisco if installed, otherwise Segoe UI).", "空欄：自動（San Francisco があれば使用、なければ Segoe UI）。", "留空：自动（已安装 San Francisco 则使用，否则使用 Segoe UI）。", "留空：自動（已安裝 San Francisco 則使用，否則使用 Segoe UI）。", "Vide : automatique (San Francisco si elle est installée, sinon Segoe UI).", "Vuoto: automatico (San Francisco se installato, altrimenti Segoe UI).", "Пусто: автоматически (San Francisco, если установлен, иначе Segoe UI).", "Leer: automatisch (San Francisco, falls installiert, sonst Segoe UI).", "비워 두면 자동(San Francisco가 있으면 사용, 없으면 Segoe UI)."],

        // Isla abierta: textos cortos, que tienen que caber en sus botones.
        ["romaji"] = ["Romaji", "Romaji", "ローマ字", "罗马音", "羅馬拼音", "Rōmaji", "Rōmaji", "Ромадзи", "Rōmaji", "로마자"],
        ["translation"] = ["Traducción", "Translation", "翻訳", "翻译", "翻譯", "Traduction", "Traduzione", "Перевод", "Übersetzung", "번역"],
        ["lift"] = ["Elevación", "Lift", "浮き上がり", "上浮", "上浮", "Élévation", "Sollevamento", "Подъём", "Anheben", "떠오르기"],
        ["glow"] = ["Brillo", "Glow", "発光", "发光", "發光", "Lueur", "Bagliore", "Свечение", "Leuchten", "빛나기"],
        ["unsung"] = ["Aparecer al cantar", "Appear when sung", "歌うと現れる", "唱到时出现", "唱到時出現", "Apparaître au chant", "Appari cantando", "Появление при пении", "Beim Singen einblenden", "부를 때 나타나기"],
        ["paused"] = ["Ocultar al pausar", "Hide when paused", "一時停止中は隠す", "暂停时隐藏", "暫停時隱藏", "Masquer en pause", "Nascondi in pausa", "Скрывать на паузе", "Bei Pause ausblenden", "일시정지 시 숨기기"],
        // Mismo nombre que da BetterLyrics a esa ventana.
        ["search"] = ["Canción y letras", "Song & lyrics", "曲と歌詞", "歌曲与歌词", "歌曲與歌詞", "Chanson et paroles", "Brano e testi", "Песня и текст", "Titel und Songtext", "노래 및 가사"],
        ["size"] = ["Tamaño", "Size", "サイズ", "大小", "大小", "Taille", "Dimensione", "Размер", "Größe", "크기"],
        ["offset"] = ["Desfase", "Offset", "ずれ補正", "偏移", "位移", "Décalage", "Ritardo", "Сдвиг", "Versatz", "오프셋"],
        ["voices"] = ["Voces", "Voices", "歌い手", "歌手", "歌手", "Voix", "Voci", "Голоса", "Stimmen", "보컬"],
        ["done"] = ["Listo", "Done", "完了", "完成", "完成", "Terminé", "Fine", "Готово", "Fertig", "완료"],
        ["everyone"] = ["Todos", "Everyone", "全員", "全体", "全體", "Tous", "Tutti", "Все", "Alle", "모두"],
        ["sync"] = ["Sincronía", "Sync", "同期", "同步", "同步", "Synchro", "Sincronia", "Синхронизация", "Synchronisierung", "동기화"],
        ["sync.adjusting"] = ["ajustando…", "adjusting…", "調整中…", "调整中…", "調整中…", "ajustement…", "regolazione…", "настройка…", "wird angepasst …", "조정 중…"],
        ["sync.held"] = ["mantenida", "held", "維持中", "保持中", "保持中", "maintenue", "mantenuta", "удерживается", "gehalten", "유지 중"],
        ["sync.rough"] = ["aproximada", "approximate", "おおよそ", "近似", "近似", "approximative", "approssimativa", "приблизительно", "ungefähr", "대략적"]
    };
}
