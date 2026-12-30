# Manual do AutoEqApo

[English](manual.md) · [Página do projeto](../README.md)

O AutoEqApo equaliza os seus fones no Windows. Você escolhe o fone, o app aplica a equalização pelo [Equalizer APO](https://sourceforge.net/projects/equalizerapo/) e um gráfico mostra o que você ouve, comparado com a curva que você quer alcançar. Se tiver um cabo, ele também mede o seu DAC ou amplificador e põe o efeito dele na conta.

<p align="center"><img src="pt/app-dark-2.png" alt="A janela do AutoEqApo: fones e equalizações à esquerda, gráfico à direita" width="80%"></p>

As telas deste manual usam um aparelho fictício, chamado "Meu DAC".

**Conteúdo**

1. [Instalar](#1-instalar)
2. [Primeiros passos](#2-primeiros-passos)
3. [A janela](#3-a-janela)
4. [Escolher o fone e a equalização](#4-escolher-o-fone-e-a-equalização)
5. [Ler o gráfico](#5-ler-o-gráfico)
6. [Curva alvo](#6-curva-alvo)
7. [Equalização Automática](#7-equalização-automática)
8. [Comparar com e sem equalização](#8-comparar-com-e-sem-equalização)
9. [Ligar, desligar e a luz de estado](#9-ligar-desligar-e-a-luz-de-estado)
10. [Medir o seu DAC ou amplificador](#10-medir-o-seu-dac-ou-amplificador)
11. [Conferir com o cabo](#11-conferir-com-o-cabo)
12. [Salvar um ajuste do aparelho](#12-salvar-um-ajuste-do-aparelho)
13. [Vários aparelhos e backup](#13-vários-aparelhos-e-backup)
14. [Ícone perto do relógio](#14-ícone-perto-do-relógio)
15. [Atalhos do teclado](#15-atalhos-do-teclado)
16. [Problemas comuns](#16-problemas-comuns)
17. [Limites: o que o app não sabe](#17-limites-o-que-o-app-não-sabe)
18. [Seus dados, atualizar e remover](#18-seus-dados-atualizar-e-remover)
19. [Seus limites de audição](#19-seus-limites-de-audição)

## 1. Instalar

Você precisa de:

- Windows 10 ou 11, 64 bits
- [Equalizer APO](https://sourceforge.net/projects/equalizerapo/) instalado. Durante a instalação dele, marque o aparelho em que você liga o fone
- [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)

Baixe o `AutoEqApo.exe` da [versão mais recente](https://github.com/ctrl-alt-bruno/AutoEqApo/releases/latest) e coloque-o na pasta que quiser. Não há instalador.

O executável não tem assinatura digital, então o Windows pode avisar na primeira vez. Clique em **Mais informações → Executar assim mesmo**.

> Se você usa o Peace ou outra interface do Equalizer APO, desligue a equalização dela. As duas se somariam.

## 2. Primeiros passos

1. Abra o app. Se aparecer um aviso no topo, clique em **Configurar**. Isso acrescenta uma linha ao `config.txt` do Equalizer APO, uma vez só. O Windows pode pedir permissão de administrador.
2. Digite a marca ou o modelo do seu fone e clique nele.
3. Pronto: a equalização recomendada já está tocando.

Medir o DAC é opcional. Sem isso, o app supõe que o aparelho não altera o som.

## 3. A janela

- **Menu** (as três linhas no canto de cima, à esquerda): tema, idioma e [seus limites de audição](#19-seus-limites-de-audição).
- **Fones:** seus fones, as equalizações de cada um e o gráfico do resultado.
- **DAC / AMP:** os aparelhos que você mediu.
- **Botão redondo:** liga e desliga a equalização. A luz ao lado mostra o estado.

A janela muda só de altura.

<p align="center"><img src="pt/menu-2.png" alt="Menu aberto com as opções de tema, idioma e audição" width="70%"></p>

**Tema** e **Idioma** começam em **Automático**, que segue o Windows: o tema muda na hora, e o idioma é inglês, a não ser que o Windows esteja em português ou espanhol. Escolha outra opção para valer a sua. Ela é aplicada na hora e fica lembrada.

## 4. Escolher o fone e a equalização

Clique em **Adicionar** (ou `Ctrl+F`) para procurar entre mais de 4 mil modelos do AutoEQ.

<p align="center"><img src="pt/search-2.png" alt="Busca com o texto zero red e o fone encontrado" width="70%"></p>

- A busca aceita apelidos, falta de espaço e erros de digitação: `hd600`, `he400 se` e `senheiser` encontram o que você quis dizer.
- Sem digitar nada, aparece a lista de marcas.
- O fone começa com a medição que o AutoEQ recomenda. Se nenhuma for recomendada, o app mostra as opções para você escolher.
- Clicar em outro fone da sua lista troca na hora, mesmo sem internet.
- Escolher um fone ou uma equalização também liga a equalização, se ela estiver desligada.
- Para tirar um fone da lista, passe o mouse sobre ele e clique em **✕**. O fone em uso não pode ser tirado.

Em **Equalização** ficam as opções do fone em uso:

- **Automática:** calculada pelo app para o alvo que você escolheu. Veja a [seção 7](#7-equalização-automática).
- **As outras:** perfis prontos do AutoEQ, com o nome de quem mediu o fone (oratory1990, crinacle, Rtings...). Elas diferem porque cada pessoa mediu outro exemplar, com outro equipamento.

Alguns fones têm versões separadas no catálogo, por exemplo com outra espuma, com cancelamento de ruído ou com um adaptador. Escolha a que corresponde ao seu uso.

## 5. Ler o gráfico

O gráfico vai do grave, à esquerda, ao agudo, à direita. Mais alto quer dizer mais forte.

| No gráfico | O que é |
|---|---|
| Linha grossa | o que toca agora: **previsto** por cálculo ou **medido** com o cabo |
| Área cinza | o seu fone no seu aparelho, sem nenhum ajuste no app nem no aparelho |
| Linha tracejada | o alvo |

A distância entre a linha grossa e a área cinza é o que a equalização e os controles do aparelho estão pondo ou tirando. Os controles do aparelho só aparecem quando você mede.

Quanto mais perto a linha grossa estiver da tracejada, mais perto você está do alvo.

As faixas embaixo ajudam a ligar o desenho ao que se ouve:

| Faixa | Frequências | O que você percebe |
|---|---|---|
| subgrave | 20 a 40 Hz | tremor, profundidade |
| impacto | 40 a 100 Hz | a batida do bumbo |
| corpo | 100 a 300 Hz | o corpo do baixo; em excesso, som abafado |
| médios | 300 Hz a 1,3 kHz | a base das vozes e dos instrumentos |
| clareza | 1,3 a 4 kHz | presença das vozes; em falta, elas soam distantes |
| brilho | 4 a 10 kHz | pratos, o "s" das vozes; em excesso, cansa |
| ar | acima de 10 kHz | sensação de espaço |

As **pontas** são regiões em que não vale se preocupar: abaixo de 30 Hz quase não se ouve, e acima de 10 kHz as medições de fone são pouco confiáveis. Por isso o **ar** nunca mostra um número. Na aba DAC / AMP, essas pontas ficam sombreadas. Para apagar o gráfico conforme a sua própria audição, veja a [seção 19](#19-seus-limites-de-audição).

O texto embaixo do gráfico diz de onde vem a curva:

- **Previsto no *(seu aparelho)*:** cálculo com a medição do seu aparelho.
- **Previsto, sem contar o DAC:** nenhum aparelho medido ainda.
- **Previsto. Este alvo pede mais que o reforço máximo:** a Automática chegou ao limite de segurança dela.
- **Medindo ao vivo:** o som real, pelo cabo.
- **Medido hoje às...** ou **Medido em...:** a última medição com o cabo, que fica no gráfico. Veja a [seção 11](#11-conferir-com-o-cabo).

## 6. Curva alvo

O alvo é o som que você quer alcançar. Clique no nome dele, acima do gráfico, para trocar.

<p align="center"><img src="pt/targets-2.png" alt="Lista de curvas alvo aberta sobre o gráfico" width="70%"></p>

- A escolha é sua e vale para todos os fones. O app só sugere o Harman over-ear 2018 no começo.
- **Harman** agrada à maioria das pessoas nos estudos, com grave reforçado. As opções **over-ear** são para fones que cobrem a orelha, e as **in-ear**, para fones que entram no ouvido.
- **Sem reforço de grave:** a mesma curva, sem o grave extra.
- **Campo difuso** e **Plano** são referências mais técnicas.
- **Ver todos** mostra o resto do que o AutoEQ publica. As últimas foram feitas para outro equipamento de medição e podem soar estranhas com a Automática.

Com um perfil pronto do AutoEQ, trocar o alvo muda só a comparação. Com a **Automática**, muda o som.

## 7. Equalização Automática

É a primeira opção da lista. O app calcula até dez filtros que levam o seu fone, tocando no seu aparelho, até o alvo:

> filtros = alvo − fone − aparelho

Ela se refaz sozinha quando você troca o alvo, o fone ou o aparelho.

- O reforço vai até 12 dB no grave e 8 dB no resto.
- Acima de 8 kHz ela segue só a tendência geral, sem perseguir cada pico.
- O volume geral baixa o necessário para o reforço não clipar. Por isso o som fica mais baixo; compense no volume do aparelho.
- Ela usa a medição **salva** do aparelho. Se depois você subir o grave num botão dele, esse grave a mais é preservado. Se quiser que ela o compense, use **Medir de novo**.

## 8. Comparar com e sem equalização

Com a equalização ligada, aperte a barra de espaço na aba Fones. Aperte de novo para voltar. A linha grossa mostra qual das duas está tocando.

As duas tocam com o mesmo volume percebido, para a mais alta não parecer melhor só por ser mais alta. É uma estimativa: a igualdade exata varia um pouco com a música.

Ao fechar a janela ou ir para a aba DAC / AMP, o som equalizado volta sozinho.

## 9. Ligar, desligar e a luz de estado

O botão redondo desliga a equalização por completo. A tela se apaga, e ficam em destaque o som original do fone e o alvo. Ao ligar, a curva desliza até o alvo; ao desligar, ela se afasta. O som muda na hora do clique. Se os efeitos de animação do Windows estiverem desligados, o gráfico também muda na hora. As listas acendem quando o mouse passa por cima.

<p align="center"><img src="pt/off-2.png" alt="Equalização desligada: só a curva original e o alvo em destaque" width="70%"></p>

Desligar e comparar com a barra de espaço são coisas diferentes: desligado é o som puro do Windows, no volume original; a barra de espaço toca o mesmo som, com o volume igualado para comparar.

A luz ao lado do botão:

| Luz | Significado |
|---|---|
| Verde | equalização ligada |
| Transparente | desligada |
| Vermelha | o som está clipando |

<p align="center"><img src="pt/clipping-2.png" alt="Luz vermelha com o aviso O som está clipando" width="70%"></p>

O vermelho fica aceso por 5 segundos, porque um estouro dura muito pouco. Se ele aparecer com frequência, abaixe o volume no programa que toca a música.

A luz acompanha o que o Windows envia ao aparelho. Ela não percebe distorção que já está na gravação nem a que nasce no aparelho ou no fone. Quando a equalização em uso não baixa o volume, tocar no máximo é normal e não acende o vermelho.

## 10. Medir o seu DAC ou amplificador

Serve para descobrir se o aparelho altera o som e para incluir isso no resultado. Você precisa de:

- um cabo P2 estéreo com ponta macho dos dois lados;
- um PC com **entrada de linha**, em geral a azul. Entrada de microfone não serve.

> **Tire o fone do ouvido antes de começar.** Durante a medição toca um chiado.

1. Abra **DAC / AMP** e clique em **Medir meu aparelho**.
2. Escolha o aparelho e a entrada do PC. Clique em **Continuar**.
3. **Primeiro, o PC:** ligue o cabo da saída verde na entrada azul e clique em **Começar**. O app mede a sua placa de som para descontar o efeito dela. Isso é feito uma vez por entrada. Dá para **Pular**, mas o resultado inclui o efeito da placa.
4. **Depois, o aparelho:** passe o cabo para a saída de fone dele, deixe o volume na metade e os controles de grave e agudo no neutro. Clique em **Começar**.

O app só guarda a medição quando a curva fica parada por 2 segundos. A equalização é desligada durante a medição e volta depois. Enquanto o cabo não é encontrado, o sinal fica quase inaudível.

Na aba **DAC / AMP**, uma linha reta quer dizer que o aparelho não muda o som.

<p align="center"><img src="pt/device.png" alt="Aba DAC / AMP medindo ao vivo um aparelho com grave reforçado" width="70%"></p>

## 11. Conferir com o cabo

Com o aparelho já medido, o botão **Conferir com o cabo**, na aba Fones, troca a previsão pelo som que sai de verdade. Ligue o cabo da saída de fone do aparelho na entrada de linha do PC antes de clicar.

<p align="center"><img src="pt/measuring-2.png" alt="Medição ao vivo sobre a área cinza do fone, com um número em cada faixa" width="70%"></p>

- A linha grossa passa a ser **medido**, sobre a área cinza do fone sem nenhum ajuste.
- Cada faixa mostra a diferença média: **+2 dB** está acima do alvo, **−2 dB** está abaixo, e **no alvo** quer dizer que a diferença é pequena demais para importar.
- Troque de equalização ou gire os controles do aparelho e veja o efeito na hora.

Os números são uma régua, não uma nota. Se você gosta de mais grave que o alvo, está certo assim.

Clique em **Parar** ao terminar. A medição também para quando você muda de aba ou fecha a janela.

A linha medida fica no gráfico, com a data.

<p align="center"><img src="pt/measured.png" alt="O gráfico depois de medir: a linha medida fica, com a hora embaixo" width="70%"></p>

- O app guarda uma medição com a equalização ligada e outra desligada, para cada fone e aparelho.
- Se os filtros mudarem, o gráfico volta à previsão até você medir de novo.
- Ele não percebe quando você gira um botão do aparelho. Depois de girar, meça de novo.
- Com um divisor (splitter), o fone e o cabo podem ficar ligados juntos. O fone pode mudar um pouco o que sai do aparelho, e a medição inclui isso.

O fone não participa desta medição: o app mede o aparelho e soma a curva publicada do fone. Por isso, um adaptador que age sobre o fone, como os de impedância, não aparece.

## 12. Salvar um ajuste do aparelho

Para aparelhos com controle de grave e agudo. O app não gira o botão por você, mas lembra o efeito daquela posição. É útil para quem prefere usar o controle do aparelho em vez da equalização.

**Salvar**

1. Desligue a equalização e deixe os controles como gosta.
2. Na aba **DAC / AMP**, clique em **Medir ao vivo**.
3. Quando a curva aparecer, clique em **Salvar ajuste**.

**Voltar a ele**

1. Em **Comparar com**, escolha **Meu ajuste**.
2. Clique em **Medir ao vivo**.
3. Gire o controle até as faixas mostrarem **no alvo**.

Cada aparelho guarda um ajuste.

## 13. Vários aparelhos e backup

Em **DAC / AMP**, **Adicionar** mede mais um aparelho. O que estiver selecionado é o que conta na aba Fones. Você pode medir o mesmo aparelho mais de uma vez, por exemplo com ajustes diferentes.

<p align="center"><img src="pt/device-options.png" alt="Menu Opções de um aparelho" width="70%"></p>

O menu **Opções** traz:

- **Renomear**
- **Medir de novo:** troca a medição e mantém o nome e o ajuste salvo
- **Apagar:** a medição da placa do PC continua guardada
- **Exportar medições:** grava a placa do PC e todos os aparelhos num arquivo
- **Importar medições:** junta um arquivo desses ao que você já tem

O app também guarda cópias com data, sozinho, antes de trocar, apagar ou importar medições.

## 14. Ícone perto do relógio

Fechar a janela não fecha o app: ele continua perto do relógio. Clique no ícone para abrir a janela. O botão direito mostra:

- **Equalização ligada:** liga e desliga
- **Abrir**
- **Iniciar com o Windows:** abre só o ícone, sem a janela
- **Sair**

O ícone é azul com a equalização ligada e cinza com ela desligada. Ao **Sair**, a última equalização continua valendo, porque quem a aplica é o Equalizer APO. Para ficar sem ela, desligue antes de sair.

## 15. Atalhos do teclado

| Tecla | Ação |
|---|---|
| `Espaço` | alterna entre com e sem equalização, na aba Fones; responde no teste de audição |
| `Ctrl+F` | procurar um fone |
| `Enter` na busca | escolhe o primeiro resultado |
| `Esc` | volta ou fecha a lista aberta |
| Setas e `Enter` | andar pelas listas e escolher |
| `Delete` | tira o fone ou apaga o aparelho selecionado |

## 16. Problemas comuns

**Mudei a equalização e o som não mudou.**
Confira se a luz está verde. Depois, abra o *Configurator* (ou *Device Selector*) do Equalizer APO e veja se o aparelho em que o fone está ligado está marcado; pode ser preciso reiniciar o PC. Programas que tocam em modo exclusivo ou ASIO não passam pelo Equalizer APO.

**"EqualizerAPO não está instalado neste computador."**
Instale o Equalizer APO e abra o app de novo.

**"O EqualizerAPO ainda não está lendo este app."**
Clique em **Configurar** e aceite o pedido do Windows.

**O som ficou mais baixo.**
É normal: o app baixa o volume geral para o reforço não clipar. Suba o volume do aparelho.

**O som ficou exagerado.**
Veja se o Peace, o programa do fabricante ou o controle de grave do aparelho também estão ligados. Os efeitos se somam.

**"Sem sinal. Confira o cabo e o volume."**
Confira se o cabo é estéreo, se está na entrada de **linha** e se o volume do aparelho está perto da metade.

**"Sinal alto demais."** Abaixe o volume do aparelho.

**"Só um canal chegou."** Encaixe bem o cabo. Cabos mono e adaptadores de headset causam isso.

**"Medindo com ruído."** Pause outros sons do PC ou aumente um pouco o volume do aparelho.

## 17. Limites: o que o app não sabe

- **O seu exemplar do fone.** As curvas são as medições publicadas de outra unidade. O resultado é uma previsão, não uma medição no seu ouvido.
- **O encaixe.** Posição, espuma, ponteira e formato do ouvido mudam o som, principalmente no grave e acima de 8 kHz.
- **Distorção, ruído, potência e impedância de saída.** O app mede só o equilíbrio entre as frequências.
- **A placa do PC com precisão perfeita.** A medição dela junta a saída e a entrada, então um desvio da saída também é descontado.

## 18. Seus dados, atualizar e remover

Tudo fica no seu computador, em `%LOCALAPPDATA%\AutoEqApo`: seus fones, seus limites de audição, as curvas baixadas, as medições (`aparelhos.json`) e as cópias (pasta `backup`). O app não envia suas medições nem suas escolhas. Ele usa a internet só para baixar do GitHub as listas, os perfis e as curvas do AutoEQ, e o que já foi baixado funciona sem conexão.

No Equalizer APO, ele escreve só no arquivo `config\autoeq-ui.txt`, além da linha única que o **Configurar** acrescenta.

**Atualizar:** clique em **Sair** no ícone perto do relógio e troque o `AutoEqApo.exe` pelo novo. Seus dados continuam.

**Remover:**

1. No ícone perto do relógio, desmarque **Iniciar com o Windows** e clique em **Sair**.
2. Apague a linha `Include: autoeq-ui.txt` do `config.txt` do Equalizer APO e o arquivo `autoeq-ui.txt`.
3. Apague o `AutoEqApo.exe` e, se não quiser guardar as medições, a pasta `%LOCALAPPDATA%\AutoEqApo`.

## 19. Seus limites de audição

A audição é mais fraca nas duas pontas do gráfico, e nos agudos ela diminui com a idade. Este teste acha onde a sua audição começa e termina, para você saber se um reforço está indo para uma região que você não ouve.

> **Não aumente o volume durante o teste.** Um som que você não ouve pode estar forte.

1. Coloque o fone, deixe o volume que você usa para ouvir música e pause outros sons. Deixe a equalização e os controles do aparelho como costuma usar.
2. Abra o menu e clique em **Meus limites** e depois em **Começar**.
3. Um tom vai ficando mais grave. Clique em **Parei de ouvir** quando ele sumir. Depois ele volta: clique em **Voltei a ouvir**.
4. O mesmo acontece no agudo. Leva cerca de um minuto. A barra de espaço também responde.

<p align="center"><img src="pt/hearing.png" alt="O teste de audição pedindo um clique quando o tom sumir" width="70%"></p>

Se as duas respostas ficarem distantes demais, o app repete aquela parte. **Parar** ou `Esc` encerra o teste sem guardar nada.

Depois, o gráfico da aba Fones apaga o que fica fora dos seus limites. Durante a medição, o número de cada faixa conta só a parte que você ouve, e uma faixa inteira de fora fica sem número.

<p align="center"><img src="pt/limits.png" alt="O gráfico apagado abaixo de 27 Hz e acima de 15 kHz" width="70%"></p>

- Se a linha grossa estiver bem acima da área cinza na parte apagada, esse reforço vai para uma região que você não ouve.
- O resultado depende do fone e do volume. O app guarda um só, então refaça o teste ao trocar um dos dois.
- Os limites mudam só o gráfico, nunca o som.
- **Esquecer meus limites** traz o gráfico inteiro de volta.
- É uma referência para o gráfico, não um exame de audição.
