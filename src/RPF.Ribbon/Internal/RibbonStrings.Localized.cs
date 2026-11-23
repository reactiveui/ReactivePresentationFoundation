// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Resources/Strings.resx.
namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Holds the translations of the ribbon strings that WPF 11.0.0 ships, one table for each language, in the order of the string identifiers.</content>
internal static partial class RibbonStrings
{
    /// <summary>Gets the translations of a language.</summary>
    /// <param name="language">The name of the culture of the language, without its region unless WPF ships a table for the region.</param>
    /// <returns>The strings in the order of the string identifiers; null when WPF ships no translation for the language.</returns>
    private static string[] GetTranslations(string language) =>
        language switch
        {
            "cs" => Czech(),
            "de" => German(),
            "es" => Spanish(),
            "fr" => French(),
            "it" => Italian(),
            "ja" => Japanese(),
            "ko" => Korean(),
            "pl" => Polish(),
            "pt-BR" => BrazilianPortuguese(),
            "ru" => Russian(),
            "tr" => Turkish(),
            "zh-Hans" => SimplifiedChinese(),
            "zh-Hant" => TraditionalChinese(),
            _ => null,
        };

    /// <summary>Gets the Czech strings.</summary>
    /// <returns>The strings in the order of the string identifiers.</returns>
    private static string[] Czech() =>
    [
        "Prvek nepředstavuje platný rozsah KeyTip.",
        "O řádek níže",
        "O řádek výše",
        "{0} může hostovat pouze objekty RibbonApplicationMenuItem, RibbonApplicationSplitMenuItem, RibbonGallery nebo " +
            "RibbonSeparator. {1} je neplatný kontejner.",
        "Parametr {0} nemůže mít hodnotu Infinity při použití typu jednotky RibbonControlLengthUnitType.Star.",
        "Parametr {0} nemůže být NaN.",
        "Parametr {0} je neplatný. Platné hodnoty jsou RibbonControlLengthUnitType.Auto, RibbonControlLengthUnitType.Pi" +
            "xel, RibbonControlLengthUnitType.Item nebo RibbonControlLengthUnitType.Star.",
        "Posun nemůže mít hodnotu Infinity ani NaN.",
        "{0} může hostovat pouze objekty RibbonMenuItem, RibbonSplitMenuItem, RibbonGallery nebo RibbonSeparator. {1} j" +
            "e neplatný kontejner.",
        "AÁBCČDĎEÉĚFGHChIÍJKLMNŇOÓPQRŘSŠTŤUÚŮVWXYÝZŽ",
        "Parametry změny velikosti jsou mimo rozsah.",
        "Přid_at galerii na panel nástrojů Rychlý přístup",
        "Přid_at na panel nástrojů Rychlý přístup",
        "Ma_ximalizovat pás karet",
        "Mi_nimalizovat pás karet",
        "Odeb_rat z panelu nástrojů Rychlý přístup",
        "Zobrazit panel ná_strojů Rychlý přístup nad pásem karet",
        "Zobrazit panel ná_strojů Rychlý přístup pod pásem karet",
        "Vše",
        "Metody RegisterStarLayoutProvider a UnregisterStarLayoutProvider třídy RibbonGroupsPanel přijímají pouze insta" +
            "nce třídy IProvideStarLayoutInfo.",
        "Další ovládací prvky",
        "Před rozšířením skla musí být okno zobrazeno.",
        "Nelze nastavit vlastnost ContextualTabGroupHeadersSource a současně vlastnost ContextualTabGroupHeaders.",
        "Cílový element nemůže získat fokus.",
        "Tuto operaci nelze provést.",
        "Prvek neexistuje nebo je virtualizovaný.",
    ];

    /// <summary>Gets the German strings.</summary>
    /// <returns>The strings in the order of the string identifiers.</returns>
    private static string[] German() =>
    [
        "Element ist kein gültiger KeyTip-Bereich.",
        "Zeile nach unten",
        "Zeile nach oben",
        "'{0}' kann nur ein RibbonApplicationMenuItem, RibbonApplicationSplitMenuItem, eine RibbonGallery oder ein Ribb" +
            "onSeparator hosten. '{1}' ist ein ungültiger Container.",
        "Der '{0}'-Parameter kann für RibbonControlLengthUnitType.Star nicht unendlich sein.",
        "\"NaN\" ist für den Parameter \"{0}\" nicht zulässig.",
        "Der '{0}'-Parameter ist nicht gültig. Gültige Werte sind RibbonControlLengthUnitType.Auto, RibbonControlLength" +
            "UnitType.Pixel, RibbonControlLengthUnitType.Item oder RibbonControlLengthUnitType.Star.",
        "Offset kann nicht unendlich oder NaN sein.",
        "'{0}' kann nur ein RibbonMenuItem, RibbonSplitMenuItem, eine RibbonGallery oder ein RibbonSeparator hosten. '{" +
            "1}' ist ein ungültiger Container.",
        LatinAlphabet,
        "Parameter für die Größenänderung außerhalb des gültigen Bereichs.",
        "G_alerie zu Symbolleiste für den Schnellzugriff hinzufügen",
        "_Zu Symbolleiste für den Schnellzugriff hinzufügen",
        "Menüband ma_ximimieren",
        "Menüband mi_nimieren",
        "Aus Symbolleiste für den Schnellzugriff entfe_rnen",
        "_Symbolleiste für den Schnellzugriff über dem Menüband anzeigen",
        "_Symbolleiste für den Schnellzugriff unter dem Menüband anzeigen",
        "Alle",
        "RibbonGroupsPanel RegisterStarLayoutProvider und UnregisterStarLayoutProvider akzeptieren nur IProvideStarLayo" +
            "utInfo-Instanzen.",
        "Weitere Steuerelemente",
        "Fenster muss vor der Erweiterung von \"glass\" angezeigt werden",
        "ContextualTabGroupHeadersSource und ContextualTabGroupHeaders können nicht beide festgelegt werden.",
        "Das Zielelement kann keinen Fokus erhalten.",
        "Der Vorgang kann nicht ausgeführt werden.",
        "Element existiert nicht oder ist virtualisiert.",
    ];

    /// <summary>Gets the Spanish strings.</summary>
    /// <returns>The strings in the order of the string identifiers.</returns>
    private static string[] Spanish() =>
    [
        "El elemento no es un ámbito de KeyTip válido.",
        "Bajar fila",
        "Subir fila",
        "'{0}' sólo puede hospedar un objeto RibbonApplicationMenuItem, RibbonApplicationSplitMenuItem, RibbonGallery o" +
            " RibbonSeparator. '{1}' es un contenedor no válido.",
        "El parámetro '{0}' no puede ser Infinity para RibbonControlLengthUnitType.Star.",
        "El parámetro '{0}' no puede ser NaN.",
        "El parámetro '{0}' no es válido. Los valores válidos son RibbonControlLengthUnitType.Auto, RibbonControlLength" +
            "UnitType.Pixel, RibbonControlLengthUnitType.Item o RibbonControlLengthUnitType.Star.",
        "El desplazamiento no puede ser infinito o NaN.",
        "'{0}' sólo puede hospedar un objeto RibbonMenuItem, RibbonSplitMenuItem, RibbonGallery o RibbonSeparator. '{1}" +
            "' es un contenedor no válido.",
        "ABCDEFGHIJKLMNÑOPQRSTUVWXYZ",
        "Parámetros de cambio de tamaño fuera de los límites.",
        "_Agregar galería a la barra de herramientas de acceso rápido",
        "_Agregar a la barra de herramientas de acceso rápido",
        "Ma_ximizar la cinta de opciones",
        "Mi_nimizar la cinta de opciones",
        "_Eliminar de la barra de herramientas de acceso rápido",
        "_Mostrar la barra de herramientas de acceso rápido por encima de la cinta de opciones",
        "_Mostrar la barra de herramientas de acceso rápido por debajo de la cinta de opciones",
        "Todos",
        "RibbonGroupsPanel RegisterStarLayoutProvider y UnregisterStarLayoutProvider solo aceptan instancias de IProvid" +
            "eStarLayoutInfo.",
        "Más controles",
        "La ventana debe mostrarse antes de ampliar la transparencia",
        "No se pueden establecer ContextualTabGroupHeadersSource y ContextualTabGroupHeaders al mismo tiempo.",
        "El elemento de destino no puede recibir el foco.",
        "No se puede realizar la operación.",
        "El elemento no existe o está virtualizado.",
    ];

    /// <summary>Gets the French strings.</summary>
    /// <returns>The strings in the order of the string identifiers.</returns>
    private static string[] French() =>
    [
        "L'élément n'est pas une étendue KeyTip valide.",
        "Descendre d'une ligne",
        "Monter d'une ligne",
        "'{0}' peut héberger uniquement un RibbonApplicationMenuItem, RibbonApplicationSplitMenuItem, RibbonGallery ou " +
            "RibbonSeparator. '{1}' est un conteneur non valide.",
        "Le paramètre '{0}' ne peut pas être Infinity pour RibbonControlLengthUnitType.Star.",
        "Le paramètre '{0}' ne peut pas être NaN.",
        "Le paramètre '{0}' n'est pas valide. Les valeurs valides sont RibbonControlLengthUnitType.Auto, RibbonControlL" +
            "engthUnitType.Pixel, RibbonControlLengthUnitType.Item, ou RibbonControlLengthUnitType.Star.",
        "L'offset ne peut pas être infini ou NaN.",
        "'{0}' peut héberger uniquement un RibbonMenuItem, RibbonSplitMenuItem, RibbonGallery ou RibbonSeparator. '{1}'" +
            " est un conteneur non valide.",
        LatinAlphabet,
        "Redimensionnez les paramètres hors limites.",
        "_Ajouter une galerie à la barre d'outils Accès rapide",
        "_Ajouter à la barre d'outils Accès rapide",
        "Agran_dir le ruban",
        "Réd_uire le ruban",
        "_Supprimer de la barre d'outils Accès rapide",
        "Affi_cher la barre d'outils Accès rapide au-dessus du ruban",
        "Affi_cher la barre d'outils Accès rapide en-dessous du ruban",
        "Tous",
        "RibbonGroupsPanel RegisterStarLayoutProvider et UnregisterStarLayoutProvider n'acceptent que les instances d'I" +
            "ProvideStarLayoutInfo.",
        "Autres contrôles",
        "La fenêtre doit être affichée avant l'extension de la transparence",
        "Impossible de définir ContextualTabGroupHeadersSource et ContextualTabGroupHeaders.",
        "L'élément cible ne peut pas recevoir le focus.",
        "Impossible d'effectuer l'opération.",
        "L'élément n'existe pas ou il est virtualisé.",
    ];

    /// <summary>Gets the Italian strings.</summary>
    /// <returns>The strings in the order of the string identifiers.</returns>
    private static string[] Italian() =>
    [
        "L'elemento non è un valido punteggio KeyTip.",
        "Riga giù",
        "Riga su",
        "'{0}' può ospitare solo RibbonApplicationMenuItem, RibbonApplicationSplitMenuItem, RibbonGallery o RibbonSepar" +
            "ator. '{1}' non è un contenitore valido.",
        "Il parametro '{0}' non può essere un valore infinito per RibbonControlLengthUnitType.Star.",
        "Il parametro '{0}' non può essere NaN.",
        "Il parametro '{0}' non è valido. I valori validi sono RibbonControlLengthUnitType.Auto, RibbonControlLengthUni" +
            "tType.Pixel, RibbonControlLengthUnitType.Item, or RibbonControlLengthUnitType.Star.",
        "L'offset non può essere un valore infinito o NaN.",
        "'{0}' può ospitare solo RibbonMenuItem, RibbonSplitMenuItem, RibbonGallery o RibbonSeparator. '{1}' non è un c" +
            "ontenitore valido.",
        LatinAlphabet,
        "Parametri di ridimensionamento fuori limite.",
        "_Aggiungi raccolta alla barra di accesso rapido",
        "_Aggiungi alla barra di accesso rapido",
        "In_grandisci barra multifunzione",
        "Ri_duci a icona barra multifunzione",
        "_Rimuovi da barra di accesso rapido",
        "_Mostra barra di accesso rapido sopra barra multifunzione",
        "_Mostra barra di accesso rapido sotto barra multifunzione",
        "Tutto",
        "RibbonGroupsPanel RegisterStarLayoutProvider e UnregisterStarLayoutProvider accettano solo istanze IProvideSta" +
            "rLayoutInfo.",
        "Altri controlli",
        "È necessario visualizzare la finestra prima di estendere la lente",
        "Impossibile impostare ContextualTabGroupHeadersSource e ContextualTabGroupHeaders.",
        "Impossibile spostare lo stato attivo sull'elemento di destinazione.",
        "Impossibile eseguire l'operazione.",
        "L'elemento non esiste o è stato virtualizzato.",
    ];

    /// <summary>Gets the Japanese strings.</summary>
    /// <returns>The strings in the order of the string identifiers.</returns>
    private static string[] Japanese() =>
    [
        "要素は KeyTip の有効なスコープではありません。",
        "下へ移動",
        "上へ移動",
        "'{0}' がホストできるのは、RibbonApplicationMenuItem、RibbonApplicationSplitMenuItem、RibbonGallery、または RibbonSeparator のみで" +
            "す。'{1}' は無効なコンテナーです。",
        "RibbonControlLengthUnitType.Star に対して、'{0}' パラメーターは Infinity にできません。",
        "'{0}' パラメーターは NaN にできません。",
        "'{0}' パラメーターが無効です。有効な値は、RibbonControlLengthUnitType.Auto、RibbonControlLengthUnitType.Pixel、RibbonControlLength" +
            "UnitType.Item、または RibbonControlLengthUnitType.Star です。",
        "オフセットは無限大または NaN にできません。",
        "'{0}' がホストできるのは、RibbonMenuItem、RibbonSplitMenuItem、RibbonGallery、または RibbonSeparator のみです。'{1}' は無効なコンテナーです。",
        LatinAlphabet,
        "制限を超えているパラメーターのサイズを変更します。",
        "ギャラリーをクイック アクセス ツール バーに追加(_A)",
        "クイック アクセス ツール バーに追加(_A)",
        "リボンの最大化(_X)",
        "リボンの最小化(_N)",
        "クイック アクセス ツール バーから削除(_R)",
        "クイック アクセス ツール バーをリボンの上に表示(_S)",
        "クイック アクセス ツール バーをリボンの下に表示(_S)",
        "すべての候補",
        "RibbonGroupsPanel RegisterStarLayoutProvider と UnregisterStarLayoutProvider は IProvideStarLayoutInfo インスタンスのみを" +
            "受け入れます。",
        "その他のボタン",
        "ウィンドウはグラスを拡張する前に表示されている必要があります",
        "ContextualTabGroupHeadersSource と ContextualTabGroupHeaders を両方とも設定できません。",
        "ターゲット要素は、フォーカスを受け取ることができません。",
        "操作を実行できません。",
        "要素が存在しないか、仮想化されています。",
    ];

    /// <summary>Gets the Korean strings.</summary>
    /// <returns>The strings in the order of the string identifiers.</returns>
    private static string[] Korean() =>
    [
        "요소가 유효한 KeyTip 범위가 아닙니다.",
        "행 아래로",
        "행 위로",
        "'{0}'은(는) RibbonApplicationMenuItem, RibbonApplicationSplitMenuItem, RibbonGallery 또는 RibbonSeparator만 호스트할 수 " +
            "있습니다. '{1}'은(는) 잘못된 컨테이너입니다.",
        "'{0}' 매개 변수는 RibbonControlLengthUnitType.Star가 Infinity일 수 없습니다.",
        "매개 변수 '{0}'은(는) NaN일 수 없습니다.",
        "'{0}' 매개 변수가 잘못되었습니다. 유효한 값은 RibbonControlLengthUnitType.Auto, RibbonControlLengthUnitType.Pixel, RibbonContro" +
            "lLengthUnitType.Item 또는 RibbonControlLengthUnitType.Star입니다.",
        "오프셋은 무한대 또는 NaN일 수 없습니다.",
        "'{0}'은(는) RibbonMenuItem, RibbonSplitMenuItem, RibbonGallery 또는 RibbonSeparator만 호스트할 수 있습니다. '{1}'은(는) 잘못된 컨테" +
            "이너입니다.",
        "ㄱㄴㄷㄹㅁㅂㅅㅇㅈㅊㅋㅌㅍㅎㅏㅑㅓㅕㅗㅛㅜㅠㅡㅣ",
        "범위를 벗어난 매개 변수의 크기를 조정하십시오.",
        "빠른 실행 도구 모음에 갤러리 추가(_A)",
        "빠른 실행 도구 모음에 추가(_A)",
        "리본 최대화(_X)",
        "리본 최소화(_N)",
        "빠른 실행 도구 모음에서 제거(_R)",
        "빠른 실행 도구 모음을 리본 위에 표시(_S)",
        "빠른 실행 도구 모음을 리본 아래에 표시(_S)",
        "전체",
        "RibbonGroupsPanel RegisterStarLayoutProvider와 UnregisterStarLayoutProvider는 IProvideStarLayoutInfo 인스턴스만 허용합니다" +
            ".",
        "기타 컨트롤",
        "투명 효과를 확장하기 전에 창을 표시해야 합니다.",
        "ContextualTabGroupHeadersSource와 ContextualTabGroupHeaders를 둘 다 설정할 수는 없습니다.",
        "대상 요소가 포커스를 받을 수 없습니다.",
        "작업을 수행할 수 없습니다.",
        "요소가 없거나 가상화되었습니다.",
    ];

    /// <summary>Gets the Polish strings.</summary>
    /// <returns>The strings in the order of the string identifiers.</returns>
    private static string[] Polish() =>
    [
        "Element nie jest prawidłowym zakresem właściwości KeyTip.",
        "Wiersz w dół",
        "Wiersz w górę",
        "„{0}” może zawierać tylko element klasy RibbonApplicationMenuItem, RibbonApplicationSplitMenuItem, RibbonGalle" +
            "ry lub RibbonSeparator. „{1}” jest nieprawidłowym kontenerem.",
        "Parametr „{0}” nie może mieć wartości Infinity w elemencie RibbonControlLengthUnitType.Star.",
        "Parametr „{0}” nie może być równy NaN.",
        "Parametr „{0}” jest nieprawidłowy. Dopuszczalne wartości to RibbonControlLengthUnitType.Auto, RibbonControlLen" +
            "gthUnitType.Pixel, RibbonControlLengthUnitType.Item i RibbonControlLengthUnitType.Star.",
        "Przesunięcie nie może być nieskończone ani mieć wartości NaN.",
        "„{0}” może zawierać tylko element klasy RibbonMenuItem, RibbonSplitMenuItem, RibbonGallery lub RibbonSeparator" +
            ". „{1}” jest nieprawidłowym kontenerem.",
        "ABCDEFGHIJKLŁMNOPRSTUWYZ",
        "Zmień wartości parametrów wykraczających poza zakres.",
        "_Dodaj galerię do paska narzędzi Szybki dostęp",
        "_Dodaj do paska narzędzi Szybki dostęp",
        "Ma_ksymalizuj Wstążkę",
        "Mi_nimalizuj Wstążkę",
        "_Usuń z paska narzędzi Szybki dostęp",
        "_Pokaż pasek narzędzi Szybki dostęp poniżej Wstążki",
        "_Pokaż pasek narzędzi Szybki dostęp powyżej Wstążki",
        "Wszyscy",
        "Obiekty RegisterStarLayoutProvider i UnregisterStarLayoutProvider klasy RibbonGroupsPanel akceptują tylko wyst" +
            "ąpienia właściwości IProvideStarLayoutInfo.",
        "Więcej formantów",
        "Przed włączeniem trybu Glass musi być wyświetlone okno",
        "Nie można skonfigurować jednocześnie właściwości ContextualTabGroupHeadersSource i ContextualTabGroupHeaders.",
        "Nie można ustawić fokusu na elemencie docelowym.",
        "Nie można wykonać operacji.",
        "Element nie istnieje albo został zwirtualizowany.",
    ];

    /// <summary>Gets the Brazilian Portuguese strings.</summary>
    /// <returns>The strings in the order of the string identifiers.</returns>
    private static string[] BrazilianPortuguese() =>
    [
        "O elemento não é um escopo KeyTip válido.",
        "Linha Para Baixo",
        "Linha Para Cima",
        "'{0}' só pode hospedar um RibbonApplicationMenuItem, um RibbonApplicationSplitMenuItem, RibbonGallery ou um Ri" +
            "bbonSeparator. '{1}' é um contêiner inválido.",
        "O parâmetro '{0}' não pode ser Infinity para RibbonControlLengthUnitType.Star.",
        "O parâmetro '{0}' não pode ser NaN.",
        "O parâmetro '{0}' não é válido. Os valores válidos são RibbonControlLengthUnitType.Auto, RibbonControlLengthUn" +
            "itType.Pixel, RibbonControlLengthUnitType.Item ou RibbonControlLengthUnitType.Star.",
        "O deslocamento não pode ser infinity ou NaN.",
        "'{0}' só pode hospedar um RibbonMenuItem, um RibbonSplitMenuItem, um RibbonGallery ou um RibbonSeparator. '{1}" +
            "' é um contêiner inválido.",
        LatinAlphabet,
        "Parâmetros de dimensionamento fora dos limites.",
        "_Adicionar galeria à Barra de Ferramentas de Acesso Rápido",
        "_Adicionar à Barra de Ferramentas de Acesso Rápido",
        "Ma_ximizar a Faixa de Opções",
        "Mi_nimizar a Faixa de Opções",
        "_Remover da Barra de Ferramentas de Acesso Rápido",
        "_Mostrar Barra de Ferramentas de Acesso Rápido acima da Faixa de Opções",
        "_Mostrar Barra de Ferramentas de Acesso Rápido abaixo da Faixa de Opções",
        "Tudo",
        "RibbonGroupsPanel RegisterStarLayoutProvider e UnregisterStarLayoutProvider só aceitam instâncias de IProvideS" +
            "tarLayoutInfo.",
        "Mais controles",
        "A janela deve ser mostrada na frente do vidro extensor",
        "Não é possível definir ContextualTabGroupHeadersSource e ContextualTabGroupHeaders.",
        "O elemento de destino não pode receber o foco.",
        "Não é possível executar a operação.",
        "O elemento não existe ou é virtualizado.",
    ];

    /// <summary>Gets the Russian strings.</summary>
    /// <returns>The strings in the order of the string identifiers.</returns>
    private static string[] Russian() =>
    [
        "Элемент не является допустимой областью KeyTip.",
        "Строка вниз",
        "Строка вверх",
        "В \"{0}\" можно размещать только элементы RibbonApplicationMenuItem, RibbonApplicationSplitMenuItem, RibbonGal" +
            "lery и RibbonSeparator. \"{1}\" не является допустимым контейнером.",
        "Параметр \"{0}\" не может иметь значение Infinity для элемента RibbonControlLengthUnitType.Star.",
        "Параметр \"{0}\" не должен иметь значение NaN.",
        "Параметр \"{0}\" не является допустимым. Допустимые значения: RibbonControlLengthUnitType.Auto, RibbonControlL" +
            "engthUnitType.Pixel, RibbonControlLengthUnitType.Item и RibbonControlLengthUnitType.Star.",
        "Смещение не может иметь значение Infinity или NaN.",
        "В \"{0}\" можно размещать только элементы RibbonMenuItem, RibbonSplitMenuItem, RibbonGallery или RibbonSeparat" +
            "or. \"{1}\" не является допустимым контейнером.",
        "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ",
        "Параметры изменения размера находятся вне допустимых границ.",
        "До_бавить галерею в панель быстрого доступа",
        "До_бавить в панель быстрого доступа",
        "Раз_вернуть ленту",
        "С_вернуть ленту",
        "_Удалить из панели быстрого доступа",
        "_Показывать панель быстрого доступа над лентой",
        "_Показывать панель быстрого доступа под лентой",
        "все",
        "Свойства RegisterStarLayoutProvider и UnregisterStarLayoutProvider элемента RibbonGroupsPanel принимают только" +
            " экземпляры IProvideStarLayoutInfo.",
        "Другие элементы",
        "Окно должно быть показано перед лупой",
        "Не удалось установить свойства ContextualTabGroupHeadersSource и ContextualTabGroupHeaders.",
        "Конечный элемент не может получить фокус.",
        "Не удается выполнить действие.",
        "Элемент не существует или является виртуализированным.",
    ];

    /// <summary>Gets the Turkish strings.</summary>
    /// <returns>The strings in the order of the string identifiers.</returns>
    private static string[] Turkish() =>
    [
        "Öğe geçerli bir KeyTip kapsamı değil.",
        "Satır Aşağı",
        "Satır Yukarı",
        "'{0}' yalnızca bir RibbonApplicationMenuItem, RibbonApplicationSplitMenuItem, RibbonGallery veya RibbonSeparat" +
            "or barındırabilir. '{1}' geçersiz bir kapsayıcı.",
        "'{0}' parametresi RibbonControlLengthUnitType.Star için Infinity olamaz.",
        "'{0}' parametresi NaN olamaz.",
        "'{0}' parametresi geçerli değil. Geçerli değerler: RibbonControlLengthUnitType.Auto, RibbonControlLengthUnitTy" +
            "pe.Pixel, RibbonControlLengthUnitType.Item veya RibbonControlLengthUnitType.Star.",
        "Offset değeri infinity veya NaN olamaz.",
        "'{0}' yalnızca bir RibbonMenuItem, RibbonSplitMenuItem, RibbonGallery veya RibbonSeparator barındırabilir. '{1" +
            "}' geçersiz bir kapsayıcı.",
        "ABCÇDEFGĞHIİJKLMNOÖPQRSŞTUÜVWXYZ",
        "Yeniden boyutlandırma parametreleri sınırların dışında.",
        "Hızlı _Erişim Araç Çubuğu'na Galeri Ekle",
        "Hızlı _Erişim Araç Çubuğu'na Ekle",
        "Ş_eridi Genişlet",
        "Şeridi _Simge Durumuna Küçült",
        "Hızlı Erişim Araç Çubuğu'ndan _Kaldır",
        "Hızlı Erişim Araç Çubuğu'nu Şeridin _Üstünde Göster",
        "Hızlı Erişim Araç Çubuğu'nu Şeridin _Altında Göster",
        "Tümünü",
        "RibbonGroupsPanel RegisterStarLayoutProvider ve UnregisterStarLayoutProvider yalnızca IProvideStarLayoutInfo ö" +
            "rneklerini kabul eder.",
        "Diğer denetimler",
        "Cam genişletilmeden önce pencere gösterilmelidir",
        "Hem ContextualTabGroupHeadersSource hem de ContextualTabGroupHeaders ayarlanamaz.",
        "Hedef öğe odak alamıyor.",
        "İşlem gerçekleştirilemez.",
        "Öğe yok veya sanallaştırılmış.",
    ];

    /// <summary>Gets the Simplified Chinese strings.</summary>
    /// <returns>The strings in the order of the string identifiers.</returns>
    private static string[] SimplifiedChinese() =>
    [
        "元素不是有效的 KeyTip 范围。",
        "下移行",
        "上移行",
        "“{0}”只能承载 RibbonApplicationMenuItem、RibbonApplicationSplitMenuItem、RibbonGallery 或 RibbonSeparator。“{1}”是无效的容器" +
            "。",
        "RibbonControlLengthUnitType.Star 的“{0}”参数不能是 Infinity。",
        "“{0}”参数不能是 NaN。",
        "“{0}”参数无效。有效值是 RibbonControlLengthUnitType.Auto、RibbonControlLengthUnitType.Pixel、RibbonControlLengthUnitType." +
            "Item 或 RibbonControlLengthUnitType.Star。",
        "偏移量不能是无穷大或 NaN。",
        "“{0}”只能承载 RibbonMenuItem、RibbonSplitMenuItem、RibbonGallery 或 RibbonSeparator。“{1}”是无效的容器。",
        LatinAlphabet,
        "调整大小参数超出界限。",
        "将库添加到快速访问工具栏(_A)",
        "添加到快速访问工具栏(_A)",
        "最大化功能区(_X)",
        "最小化功能区(_N)",
        "从快速访问工具栏中删除(_R)",
        "在功能区上方显示快速访问工具栏(_S)",
        "在功能区下方显示快速访问工具栏(_S)",
        "全部",
        "RibbonGroupsPanel 的 RegisterStarLayoutProvider 和 UnregisterStarLayoutProvider 只接受 IProvideStarLayoutInfo 实例。",
        "其他控件",
        "在扩展玻璃之前必须显示窗口",
        "不能同时设置 ContextualTabGroupHeadersSource 和 ContextualTabGroupHeaders。",
        "目标元素无法接收焦点。",
        "无法执行操作。",
        "元素不存在或已虚拟化。",
    ];

    /// <summary>Gets the Traditional Chinese strings.</summary>
    /// <returns>The strings in the order of the string identifiers.</returns>
    private static string[] TraditionalChinese() =>
    [
        "項目不是有效的 KeyTip 範圍。",
        "向下一列",
        "向上一列",
        "'{0}' 只能裝載 RibbonApplicationMenuItem、RibbonApplicationSplitMenuItem、RibbonGallery 或 RibbonSeparator。'{1}' 是無效的" +
            "容器。",
        "RibbonControlLengthUnitType.Star 的 '{0}' 參數不能是 Infinity。",
        "'{0}' 參數不能是 NaN。",
        "'{0}' 參數無效。有效的值包括 RibbonControlLengthUnitType.Auto、RibbonControlLengthUnitType.Pixel、RibbonControlLengthUnitTy" +
            "pe.Item 或 RibbonControlLengthUnitType.Star。",
        "位移不能是無限大或 NaN。",
        "'{0}' 只能裝載 RibbonMenuItem、RibbonSplitMenuItem、RibbonGallery 或 RibbonSeparator。'{1}' 是無效的容器。",
        LatinAlphabet,
        "調整大小參數超出範圍。",
        "新增組件庫至快速存取工具列(_A)",
        "新增至快速存取工具列(_A)",
        "將功能區最大化(_X)",
        "將功能區最小化(_N)",
        "從快速存取工具列移除(_R)",
        "在功能區上方顯示快速存取工具列(_S)",
        "在功能區下方顯示快速存取工具列(_S)",
        "ALL",
        "RibbonGroupsPanel RegisterStarLayoutProvider 和 UnregisterStarLayoutProvider 只接受 IProvideStarLayoutInfo 執行個體。",
        "其他控制項",
        "視窗必須在延伸玻璃效果之前顯示",
        "無法同時設定 ContextualTabGroupHeadersSource 與 ContextualTabGroupHeaders。",
        "目標項目無法接收焦點。",
        "無法執行操作。",
        "項目不存在或它是虛擬的。",
    ];
}
