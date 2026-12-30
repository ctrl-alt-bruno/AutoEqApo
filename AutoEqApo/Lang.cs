global using static AutoEqApo.Translation;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Markup;

namespace AutoEqApo;

/// <summary>O idioma da tela. Segue o do Windows, com inglês para os que o app não fala, a menos que a pessoa escolha.</summary>
public sealed class Lang : INotifyPropertyChanged
{
    public static readonly (string Code, string Name)[] All = [("en", "English"), ("pt", "Português"), ("es", "Español")];

    internal static Func<string> WindowsLanguage = () => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;

    /// <summary>Para a tela: os textos do XAML se refazem quando Code muda.</summary>
    internal static Lang Live { get; } = new();

    static string _code = Resolve(null);

    /// <summary>"en", "pt" ou "es".</summary>
    public string Code => _code;

    public static event Action? Changed;
    public event PropertyChangedEventHandler? PropertyChanged;

    static string Resolve(string? choice)
    {
        var code = choice ?? WindowsLanguage();
        return All.Any(l => l.Code == code) ? code : "en";
    }

    /// <param name="choice">Nulo segue o Windows.</param>
    public static void Use(string? choice)
    {
        var code = Resolve(choice);
        if (code == _code) return;
        _code = code;
        Live.PropertyChanged?.Invoke(Live, new(nameof(Code)));
        Changed?.Invoke();
    }
}

/// <summary>No XAML: {local:T 'texto em português'}.</summary>
[MarkupExtensionReturnType(typeof(object))]
public sealed class TExtension(string text) : MarkupExtension
{
    [ConstructorArgument("text")] public string Text { get; set; } = text;

    public override object ProvideValue(IServiceProvider services) =>
        new Binding(nameof(Lang.Code)) { Source = Lang.Live, Mode = BindingMode.OneWay, Converter = Translator.One, ConverterParameter = Text }.ProvideValue(services);

    sealed class Translator : IValueConverter
    {
        public static readonly Translator One = new();
        public object Convert(object value, Type type, object text, CultureInfo culture) => T((string)text);
        public object ConvertBack(object value, Type type, object text, CultureInfo culture) => throw new NotSupportedException();
    }
}

/// <summary>Os textos são escritos em português no código, e aqui estão em inglês e espanhol.</summary>
public static class Translation
{
    /// <summary>Textos pedidos que não estão na tabela. Os testes exigem que fique vazia.</summary>
    internal static readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> Missing = new();

    public static string T(string text)
    {
        if (!Table.TryGetValue(text, out var other)) { Missing[text] = true; return text; }
        return Lang.Live.Code switch { "en" => other.En, "es" => other.Es, _ => text };
    }

    public static string T(string text, params object?[] values) => string.Format(CultureInfo.CurrentCulture, T(text), values);

    internal static readonly Dictionary<string, (string En, string Es)> Table = new()
    {
        // Janela
        ["AutoEQ para EqualizerAPO"] = ("AutoEQ for EqualizerAPO", "AutoEQ para EqualizerAPO"),
        ["Fones"] = ("Headphones", "Auriculares"),
        ["Menu"] = ("Menu", "Menú"),
        ["Tema"] = ("Theme", "Tema"),
        ["Idioma"] = ("Language", "Idioma"),
        ["Automático"] = ("Automatic", "Automático"),
        ["igual ao Windows"] = ("same as Windows", "igual que Windows"),
        ["Claro"] = ("Light", "Claro"),
        ["Escuro"] = ("Dark", "Oscuro"),
        ["Configurar"] = ("Set up", "Configurar"),
        ["Configurando…"] = ("Setting up…", "Configurando…"),
        ["Configuração não concluída."] = ("Setup was not completed.", "No se completó la configuración."),
        ["EqualizerAPO não encontrado."] = ("EqualizerAPO not found.", "No se encontró EqualizerAPO."),
        ["EqualizerAPO não está instalado neste computador."] = ("EqualizerAPO is not installed on this computer.", "EqualizerAPO no está instalado en este equipo."),
        ["O EqualizerAPO ainda não está lendo este app. Configurar adiciona uma linha no config.txt."] =
            ("EqualizerAPO is not reading this app yet. Set up adds one line to config.txt.", "EqualizerAPO todavía no lee esta aplicación. Configurar añade una línea a config.txt."),
        ["Gravado, mas o EqualizerAPO ainda não lê este arquivo. Clique em Configurar."] =
            ("Saved, but EqualizerAPO is not reading this file yet. Click Set up.", "Guardado, pero EqualizerAPO todavía no lee este archivo. Haz clic en Configurar."),
        ["Sem permissão para gravar na pasta do EqualizerAPO. Clique em Configurar."] =
            ("No permission to write to the EqualizerAPO folder. Click Set up.", "Sin permiso para escribir en la carpeta de EqualizerAPO. Haz clic en Configurar."),
        ["AutoEQ continua rodando"] = ("AutoEQ is still running", "AutoEQ sigue en ejecución"),
        ["Clique no ícone perto do relógio para abrir ou desligar."] = ("Click the icon near the clock to open it or turn it off.", "Haz clic en el icono junto al reloj para abrirlo o apagarlo."),

        // Ligar e luz
        ["Equalização"] = ("Equalization", "Ecualización"),
        ["Ligar a equalização"] = ("Turn equalization on", "Activar la ecualización"),
        ["Desligar a equalização"] = ("Turn equalization off", "Desactivar la ecualización"),
        ["Equalização ligada, sem clipar"] = ("Equalization on, not clipping", "Ecualización activada, sin saturación"),
        ["O som está clipando"] = ("The sound is clipping", "El sonido se está saturando"),
        ["Equalização desligada"] = ("Equalization off", "Ecualización desactivada"),

        // Ícone perto do relógio
        ["Equalização ligada"] = ("Equalization on", "Ecualización activada"),
        ["Iniciar com o Windows"] = ("Start with Windows", "Iniciar con Windows"),
        ["Abrir"] = ("Open", "Abrir"),
        ["Sair"] = ("Exit", "Salir"),
        ["sem perfil"] = ("no profile", "sin perfil"),
        ["ligado"] = ("on", "activado"),
        ["desligado"] = ("off", "desactivado"),

        // Fones
        ["Fone"] = ("Headphone", "Auricular"),
        ["Adicionar"] = ("Add", "Añadir"),
        ["Procurar outro fone (Ctrl+F)"] = ("Find another headphone (Ctrl+F)", "Buscar otro auricular (Ctrl+F)"),
        ["Adicionar fone"] = ("Add headphone", "Añadir auricular"),
        ["Meus fones"] = ("My headphones", "Mis auriculares"),
        ["Equalização do fone"] = ("Headphone equalization", "Ecualización del auricular"),
        ["Tirar dos meus fones"] = ("Remove from my headphones", "Quitar de mis auriculares"),
        ["Automática"] = ("Automatic", "Automática"),
        ["segue o alvo"] = ("follows the target", "sigue el objetivo"),
        ["recomendada"] = ("recommended", "recomendada"),
        [", recomendada"] = (", recommended", ", recomendada"),
        [", em uso"] = (", in use", ", en uso"),
        ["{0}, {1} fones"] = ("{0}, {1} headphones", "{0}, {1} auriculares"),
        ["{0} versões"] = ("{0} versions", "{0} versiones"),
        ["{0}, medido em {1}"] = ("{0}, measured on {1}", "{0}, medido el {1}"),
        ["Calculando a equalização…"] = ("Computing the equalization…", "Calculando la ecualización…"),

        // Busca
        ["Voltar"] = ("Back", "Volver"),
        ["Voltar (Esc)"] = ("Back (Esc)", "Volver (Esc)"),
        ["Buscar fone"] = ("Search headphone", "Buscar auricular"),
        ["Marca ou modelo"] = ("Brand or model", "Marca o modelo"),
        ["Buscar em {0}"] = ("Search in {0}", "Buscar en {0}"),
        ["Fones encontrados"] = ("Headphones found", "Auriculares encontrados"),
        ["Nada exato. Parecidos:"] = ("No exact match. Similar:", "Sin resultados exactos. Parecidos:"),
        ["Nenhum fone encontrado. Tente só a marca ou parte do modelo."] = ("No headphone found. Try just the brand or part of the model.", "No se encontró ningún auricular. Prueba solo la marca o parte del modelo."),
        ["Carregando a lista de fones…"] = ("Loading the headphone list…", "Cargando la lista de auriculares…"),
        ["Baixando a lista de fones…"] = ("Downloading the headphone list…", "Descargando la lista de auriculares…"),
        ["Não foi possível baixar a lista do AutoEQ.\n{0}"] = ("Could not download the AutoEQ list.\n{0}", "No se pudo descargar la lista de AutoEQ.\n{0}"),
        ["Baixando {0}…"] = ("Downloading {0}…", "Descargando {0}…"),
        ["Erro ao baixar o perfil: {0}"] = ("Error downloading the profile: {0}", "Error al descargar el perfil: {0}"),
        ["perfil sem filtros"] = ("profile without filters", "perfil sin filtros"),
        ["lista vazia"] = ("empty list", "lista vacía"),
        ["curva sem a coluna {0}"] = ("curve without the {0} column", "curva sin la columna {0}"),

        // Alvo
        ["Alvo"] = ("Target", "Objetivo"),
        ["Escolher a curva alvo. Só muda o som com a equalização Automática"] =
            ("Choose the target curve. It only changes the sound with Automatic equalization", "Elegir la curva objetivo. Solo cambia el sonido con la ecualización Automática"),
        ["Curvas alvo"] = ("Target curves", "Curvas objetivo"),
        ["sem reforço de grave"] = ("no bass boost", "sin refuerzo de graves"),
        ["sugerido"] = ("suggested", "sugerido"),
        ["Ver todos"] = ("See all", "Ver todos"),
        ["mais {0}"] = ("{0} more", "{0} más"),
        ["Outros"] = ("Others", "Otros"),
        ["Feitos para outro equipamento de medição"] = ("Made for other measurement equipment", "Hechos para otro equipo de medición"),
        ["Plano"] = ("Flat", "Plano"),
        [" sem reforço"] = (" without boost", " sin refuerzo"),
        [" com grave"] = (" with bass", " con graves"),
        ["Campo difuso"] = ("Diffuse field", "Campo difuso"),
        ["com filtros Harman"] = ("with Harman filters", "con filtros Harman"),
        ["com filtro de agudo Harman"] = ("with Harman treble filter", "con filtro de agudos Harman"),
        ["-1 dB por oitava"] = ("-1 dB per octave", "-1 dB por octava"),
        ["Não foi possível baixar o alvo {0}. Confira a internet."] = ("Could not download the target {0}. Check your internet connection.", "No se pudo descargar el objetivo {0}. Comprueba la conexión a internet."),

        // Gráfico
        ["subgrave"] = ("sub-bass", "subgrave"),
        ["impacto"] = ("impact", "impacto"),
        ["corpo"] = ("body", "cuerpo"),
        ["médios"] = ("mids", "medios"),
        ["clareza"] = ("clarity", "claridad"),
        ["brilho"] = ("treble", "brillo"),
        ["ar"] = ("air", "aire"),
        ["no alvo"] = ("on target", "en objetivo"),
        ["alvo"] = ("target", "objetivo"),
        ["Gráfico: {0}, comparado com {1} ({2})"] = ("Chart: {0}, compared with {1} ({2})", "Gráfico: {0}, comparado con {1} ({2})"),
        ["Baixando a curva do fone…"] = ("Downloading the headphone curve…", "Descargando la curva del auricular…"),
        ["medido"] = ("measured", "medido"),
        ["previsto"] = ("predicted", "previsto"),
        ["O fone sem nenhum ajuste, nem no app nem no aparelho"] = ("The headphone with no adjustment, in the app or on the device", "El auricular sin ningún ajuste, ni en la app ni en el dispositivo"),
        ["Medido hoje às {0:t} no {1}"] = ("Measured today at {0:t} on {1}", "Medido hoy a las {0:t} en {1}"),
        ["Medido em {0:d} no {1}"] = ("Measured on {0:d} on {1}", "Medido el {0:d} en {1}"),
        ["Previsto. Este alvo pede mais que o reforço máximo"] = ("Predicted. This target asks for more than the maximum boost", "Previsto. Este objetivo pide más que el refuerzo máximo"),
        ["Previsto, sem contar o DAC"] = ("Predicted, not including the DAC", "Previsto, sin contar el DAC"),
        ["Previsto no {0}"] = ("Predicted on {0}", "Previsto en {0}"),
        ["Medir meu DAC"] = ("Measure my DAC", "Medir mi DAC"),
        ["Conferir com o cabo"] = ("Check with cable", "Comprobar con cable"),
        ["Parar"] = ("Stop", "Detener"),
        ["Toca um som de teste e mede o que sai do aparelho, com o cabo da saída de fone na entrada do PC"] =
            ("Plays a test sound and measures what comes out of the device, with a cable from its headphone output to the PC input",
             "Reproduce un sonido de prueba y mide lo que sale del dispositivo, con un cable de su salida de auriculares a la entrada del PC"),
        ["Não foi possível baixar a curva deste fone. Confira a internet."] = ("Could not download this headphone's curve. Check your internet connection.", "No se pudo descargar la curva de este auricular. Comprueba la conexión a internet."),

        // Limites de audição
        ["Audição"] = ("Hearing", "Audición"),
        ["Meus limites"] = ("My limits", "Mis límites"),
        ["{0} a {1}"] = ("{0} to {1}", "{0} a {1}"),
        ["Coloque o fone, deixe o volume que você usa para ouvir música e pause outros sons. Um tom vai sumir aos poucos e depois voltar, primeiro no grave e depois no agudo. Leva cerca de um minuto.\n\nNão aumente o volume durante o teste: um som que você não ouve pode estar forte."] = ("Put your headphones on, set the volume you use for music and pause other sounds. A tone will slowly fade out of hearing and then return, first in the bass and then in the treble. It takes about a minute.\n\nDo not raise the volume during the test: a sound you cannot hear may still be loud.", "Ponte los auriculares, deja el volumen que usas para escuchar música y pausa otros sonidos. Un tono dejará de oírse poco a poco y luego volverá, primero en los graves y después en los agudos. Tarda cerca de un minuto.\n\nNo subas el volumen durante la prueba: un sonido que no oyes puede estar fuerte."),
        ["Parte {0} de 4"] = ("Part {0} of 4", "Parte {0} de 4"),
        ["Não deu para ter certeza. Vamos repetir esta parte."] = ("That was not clear enough. Let's repeat this part.", "No quedó claro. Vamos a repetir esta parte."),
        ["O tom está ficando mais grave. Clique quando parar de ouvir."] = ("The tone is getting lower. Click when you stop hearing it.", "El tono se vuelve más grave. Haz clic cuando dejes de oírlo."),
        ["O tom está ficando mais agudo. Clique quando parar de ouvir."] = ("The tone is getting higher. Click when you stop hearing it.", "El tono se vuelve más agudo. Haz clic cuando dejes de oírlo."),
        ["Agora ele está voltando. Clique quando ouvir de novo."] = ("Now it is coming back. Click when you hear it again.", "Ahora está volviendo. Haz clic cuando lo oigas de nuevo."),
        ["Parei de ouvir"] = ("I stopped hearing it", "Dejé de oírlo"),
        ["Voltei a ouvir"] = ("I hear it again", "Lo oigo de nuevo"),
        ["Pronto"] = ("Done", "Listo"),
        ["Último teste"] = ("Last test", "Última prueba"),
        ["Você ouve de {0}."] = ("You hear from {0}.", "Oyes de {0}."),
        ["Ver no gráfico"] = ("See it on the chart", "Ver en el gráfico"),
        ["Testar de novo"] = ("Test again", "Repetir la prueba"),
        ["Esquecer meus limites"] = ("Forget my limits", "Olvidar mis límites"),
        ["Não foi possível tocar o som. Confira se o aparelho está ligado."] = ("Could not play the sound. Check that the device is on.", "No se pudo reproducir el sonido. Comprueba que el dispositivo esté encendido."),

        // DAC / AMP
        ["Nenhum aparelho medido"] = ("No device measured", "Ningún dispositivo medido"),
        ["Meça o seu DAC ou amplificador para ver o que ele faz com o som e incluir isso no resultado dos seus fones."] =
            ("Measure your DAC or amplifier to see what it does to the sound and include that in your headphones' result.",
             "Mide tu DAC o amplificador para ver qué hace con el sonido e incluirlo en el resultado de tus auriculares."),
        ["Você vai precisar de"] = ("You will need", "Vas a necesitar"),
        ["Um cabo P2 estéreo com ponta macho dos dois lados."] = ("A stereo 3.5 mm cable, male on both ends.", "Un cable estéreo de 3,5 mm, macho en los dos extremos."),
        ["Um PC com entrada de linha, em geral a azul. Entrada de microfone não serve."] = ("A PC with a line input, usually the blue one. A microphone input will not do.", "Un PC con entrada de línea, normalmente la azul. La entrada de micrófono no sirve."),
        ["Como funciona"] = ("How it works", "Cómo funciona"),
        ["1. A placa do seu PC já está medida. Este passo está pronto."] = ("1. Your PC's sound card is already measured. This step is done.", "1. La tarjeta de sonido de tu PC ya está medida. Este paso está listo."),
        ["1. O cabo liga a saída verde do PC na entrada azul, para o app conhecer a sua placa e descontar o efeito dela."] =
            ("1. The cable connects the PC's green output to the blue input, so the app can learn your sound card and subtract its effect.",
             "1. El cable conecta la salida verde del PC con la entrada azul, para que la aplicación conozca tu tarjeta y descuente su efecto."),
        ["2. O cabo passa para a saída de fone do aparelho."] = ("2. The cable moves to the device's headphone output.", "2. El cable pasa a la salida de auriculares del dispositivo."),
        ["3. O app mede em alguns segundos. O resultado fica só neste computador."] = ("3. The app measures in a few seconds. The result stays on this computer.", "3. La aplicación mide en unos segundos. El resultado se queda en este equipo."),
        ["Medir meu aparelho"] = ("Measure my device", "Medir mi dispositivo"),
        ["Importar backup"] = ("Import backup", "Importar copia"),
        ["Meus aparelhos"] = ("My devices", "Mis dispositivos"),
        ["Medir mais um aparelho"] = ("Measure another device", "Medir otro dispositivo"),
        ["Adicionar aparelho"] = ("Add device", "Añadir dispositivo"),
        ["Comparar com"] = ("Compare with", "Comparar con"),
        ["Opções"] = ("Options", "Opciones"),
        ["Opções do aparelho"] = ("Device options", "Opciones del dispositivo"),
        ["Nome do aparelho"] = ("Device name", "Nombre del dispositivo"),
        ["Medir ao vivo"] = ("Measure live", "Medir en vivo"),
        ["Salvar ajuste"] = ("Save setting", "Guardar ajuste"),
        ["Para aparelhos com controle de tom: lembra o ajuste de agora, para você voltar a ele depois"] =
            ("For devices with tone controls: remembers the current setting, so you can return to it later",
             "Para dispositivos con control de tono: recuerda el ajuste actual, para que puedas volver a él después"),
        ["Placa do PC ainda não medida"] = ("PC sound card not measured yet", "Tarjeta del PC aún sin medir"),
        ["Placa do PC medida em {0:d}"] = ("PC sound card measured on {0:d}", "Tarjeta del PC medida el {0:d}"),
        ["Placa do PC medida"] = ("PC sound card measured", "Tarjeta del PC medida"),
        ["Neutro"] = ("Neutral", "Neutro"),
        ["neutro"] = ("neutral", "neutro"),
        ["som sem alteração"] = ("unchanged sound", "sonido sin cambios"),
        ["Meu ajuste"] = ("My setting", "Mi ajuste"),
        ["meu ajuste"] = ("my setting", "mi ajuste"),
        ["salvo por você"] = ("saved by you", "guardado por ti"),
        ["aparelho"] = ("device", "dispositivo"),
        ["Inclui o efeito da placa do PC, que não foi medida"] = ("Includes the effect of the PC sound card, which was not measured", "Incluye el efecto de la tarjeta del PC, que no se midió"),
        ["Medição do aparelho, comparada com o seu ajuste"] = ("Device measurement, compared with your setting", "Medición del dispositivo, comparada con tu ajuste"),
        ["Uma linha reta é o ideal: o aparelho não muda o som"] = ("A straight line is ideal: the device does not change the sound", "Una línea recta es lo ideal: el dispositivo no cambia el sonido"),
        ["Renomear"] = ("Rename", "Cambiar nombre"),
        ["Medir de novo"] = ("Measure again", "Medir de nuevo"),
        ["Apagar"] = ("Delete", "Eliminar"),
        ["Exportar medições"] = ("Export measurements", "Exportar mediciones"),
        ["Importar medições"] = ("Import measurements", "Importar mediciones"),
        ["Medições"] = ("Measurements", "Mediciones"),
        ["AutoEqApo medições {0:yyyy-MM-dd}.json"] = ("AutoEqApo measurements {0:yyyy-MM-dd}.json", "AutoEqApo mediciones {0:yyyy-MM-dd}.json"),
        ["Apagar medição"] = ("Delete measurement", "Eliminar medición"),
        ["Apagar a medição de {0}?\n\nA medição da placa do PC continua guardada."] = ("Delete the measurement of {0}?\n\nThe PC sound card measurement is kept.", "¿Eliminar la medición de {0}?\n\nLa medición de la tarjeta del PC se conserva."),
        ["Medição de {0} apagada."] = ("Measurement of {0} deleted.", "Medición de {0} eliminada."),
        ["Exportado: a placa do PC e todos os aparelhos."] = ("Exported: the PC sound card and all devices.", "Exportado: la tarjeta del PC y todos los dispositivos."),
        ["Não foi possível gravar esse arquivo."] = ("Could not write that file.", "No se pudo guardar ese archivo."),
        ["Esse arquivo não é um backup de medições."] = ("That file is not a measurement backup.", "Ese archivo no es una copia de mediciones."),
        ["O arquivo traz outra medição da placa do PC. Trocar a atual por ela?"] = ("The file has a different measurement of the PC sound card. Replace the current one?", "El archivo trae otra medición de la tarjeta del PC. ¿Reemplazar la actual?"),
        ["Importado. Nenhum aparelho novo."] = ("Imported. No new devices.", "Importado. Ningún dispositivo nuevo."),
        ["Importado: 1 aparelho novo."] = ("Imported: 1 new device.", "Importado: 1 dispositivo nuevo."),
        ["Importado: {0} aparelhos novos."] = ("Imported: {0} new devices.", "Importado: {0} dispositivos nuevos."),
        ["Não foi possível guardar a medição neste computador."] = ("Could not save the measurement on this computer.", "No se pudo guardar la medición en este equipo."),
        ["Desligue a equalização para salvar só o ajuste do aparelho."] = ("Turn equalization off to save only the device's setting.", "Desactiva la ecualización para guardar solo el ajuste del dispositivo."),
        ["Trocar o ajuste salvo pelo de agora?"] = ("Replace the saved setting with the current one?", "¿Reemplazar el ajuste guardado por el actual?"),
        ["Ajuste salvo. Para voltar a ele, compare com \"Meu ajuste\" e mude o aparelho até as linhas se encontrarem."] =
            ("Setting saved. To return to it, compare with \"My setting\" and adjust the device until the lines meet.",
             "Ajuste guardado. Para volver a él, compara con \"Mi ajuste\" y cambia el dispositivo hasta que las líneas coincidan."),

        // Medir
        ["Medir um aparelho"] = ("Measure a device", "Medir un dispositivo"),
        ["Aparelho"] = ("Device", "Dispositivo"),
        ["Entrada do PC"] = ("PC input", "Entrada del PC"),
        ["Continuar"] = ("Continue", "Continuar"),
        ["Começar"] = ("Start", "Empezar"),
        ["Pular"] = ("Skip", "Omitir"),
        ["Procurar de novo"] = ("Search again", "Buscar de nuevo"),
        ["Escolha o DAC ou amplificador e a entrada de linha do PC, em geral a azul."] = ("Choose the DAC or amplifier and the PC's line input, usually the blue one.", "Elige el DAC o amplificador y la entrada de línea del PC, normalmente la azul."),
        ["Primeiro, o seu PC"] = ("First, your PC", "Primero, tu PC"),
        ["Ligue o cabo da saída verde do PC na entrada azul. O app mede a sua placa uma vez, para descontar o efeito dela.\n\nTire o fone do ouvido: durante a medição toca um chiado."] =
            ("Connect the cable from the PC's green output to the blue input. The app measures your sound card once, to subtract its effect.\n\nTake your headphones off: a hiss plays during the measurement.",
             "Conecta el cable de la salida verde del PC a la entrada azul. La aplicación mide tu tarjeta una vez, para descontar su efecto.\n\nQuítate los auriculares: durante la medición suena un siseo."),
        ["Passe o cabo para a saída de fone do aparelho; a outra ponta continua na entrada azul. Deixe o volume na metade. Se houver controles de grave e agudo, deixe-os no neutro.\n\nNinguém deve usar o fone agora."] =
            ("Move the cable to the device's headphone output; the other end stays in the blue input. Set the volume halfway. If there are bass and treble controls, set them to neutral.\n\nNobody should be wearing headphones now.",
             "Pasa el cable a la salida de auriculares del dispositivo; el otro extremo sigue en la entrada azul. Deja el volumen a la mitad. Si hay controles de graves y agudos, déjalos en neutro.\n\nNadie debe llevar auriculares ahora."),
        ["Medir o PC de novo"] = ("Measure the PC again", "Medir el PC de nuevo"),
        ["Medir o PC"] = ("Measure the PC", "Medir el PC"),
        ["A placa do PC já está medida, e o app só troca a medição se a nova terminar bem.\n\nMedir de novo?"] =
            ("The PC sound card is already measured, and the app only replaces that if the new measurement finishes well.\n\nMeasure again?",
             "La tarjeta del PC ya está medida, y la aplicación solo cambia la medición si la nueva termina bien.\n\n¿Medir de nuevo?"),
        ["Não foi possível listar os aparelhos: {0}"] = ("Could not list the devices: {0}", "No se pudieron listar los dispositivos: {0}"),
        ["Escolha o aparelho para continuar."] = ("Choose the device to continue.", "Elige el dispositivo para continuar."),
        ["Nenhum aparelho encontrado. Ligue o seu e procure de novo."] = ("No device found. Turn yours on and search again.", "No se encontró ningún dispositivo. Enciende el tuyo y busca de nuevo."),
        ["Nenhuma entrada encontrada. Ligue o cabo na entrada azul e procure de novo."] = ("No input found. Plug the cable into the blue input and search again.", "No se encontró ninguna entrada. Conecta el cable a la entrada azul y busca de nuevo."),
        ["Ligue o cabo na saída verde do PC."] = ("Plug the cable into the PC's green output.", "Conecta el cable a la salida verde del PC."),
        ["Ligue o cabo na entrada de linha do PC, em geral a azul."] = ("Plug the cable into the PC's line input, usually the blue one.", "Conecta el cable a la entrada de línea del PC, normalmente la azul."),
        ["{0} não encontrado. Confira se está ligado."] = ("{0} not found. Check that it is on.", "No se encontró {0}. Comprueba que esté encendido."),
        ["Procurando o cabo…"] = ("Looking for the cable…", "Buscando el cable…"),
        ["Cabo encontrado. Medindo…"] = ("Cable found. Measuring…", "Cable encontrado. Midiendo…"),
        ["Sem sinal. Confira o cabo e o volume."] = ("No signal. Check the cable and the volume.", "Sin señal. Comprueba el cable y el volumen."),
        ["O sinal sumiu. Confira o cabo e o volume."] = ("The signal is gone. Check the cable and the volume.", "La señal desapareció. Comprueba el cable y el volumen."),
        ["Sinal alto demais. Abaixe o volume do aparelho."] = ("The signal is too loud. Lower the device's volume.", "La señal es demasiado alta. Baja el volumen del dispositivo."),
        ["Só um canal chegou. Encaixe bem o cabo; ele precisa ser estéreo."] = ("Only one channel arrived. Push the cable all the way in; it must be stereo.", "Solo llegó un canal. Encaja bien el cable; tiene que ser estéreo."),
        ["Medindo com ruído. Pause outros sons ou aumente o volume."] = ("Measuring with noise. Pause other sounds or raise the volume.", "Midiendo con ruido. Pausa otros sonidos o sube el volumen."),
        ["Medindo ao vivo"] = ("Measuring live", "Midiendo en vivo"),
        ["Medindo com o equalizador ligado"] = ("Measuring with the equalizer on", "Midiendo con el ecualizador activado"),
        ["O áudio foi interrompido. Tentando de novo…"] = ("Audio was interrupted. Trying again…", "El audio se interrumpió. Intentando de nuevo…"),
        ["Trocando a equalização…"] = ("Switching the equalization…", "Cambiando la ecualización…"),
        ["Medindo… {0:0%}"] = ("Measuring… {0:0%}", "Midiendo… {0:0%}"),
        ["Medindo… não mexa no aparelho nem no cabo."] = ("Measuring… do not touch the device or the cable.", "Midiendo… no toques el dispositivo ni el cable."),
        ["Placa do PC medida. Agora passe o cabo para o aparelho."] = ("PC sound card measured. Now move the cable to the device.", "Tarjeta del PC medida. Ahora pasa el cable al dispositivo."),
        ["Os canais estão com {0:0.0} dB de diferença. Confira o cabo e aumente um pouco o volume do aparelho."] =
            ("The channels are {0:0.0} dB apart. Check the cable and raise the device's volume a little.", "Los canales tienen {0:0.0} dB de diferencia. Comprueba el cable y sube un poco el volumen del dispositivo."),
    };
}
