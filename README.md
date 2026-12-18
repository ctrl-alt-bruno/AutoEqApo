# AutoEqApo

Uma interface mínima para o [Equalizer APO](https://sourceforge.net/projects/equalizerapo/) com um único objetivo: aplicar as equalizações do [AutoEQ](https://github.com/jaakkopasanen/AutoEq) no seu fone de ouvido.

- Busque o modelo do fone e escolha a medição (oratory1990, crinacle, Rtings...)
- Ligue e desligue a equalização com um clique
- Ajuste fino com três knobs: **graves** (105 Hz), **médios** (1 kHz) e **agudos** (8 kHz)
- Preamp calculado automaticamente para não distorcer
- Ícone perto do relógio com liga/desliga no clique direito, e opção de iniciar com o Windows

## Requisitos

- Windows 10/11
- [Equalizer APO](https://sourceforge.net/projects/equalizerapo/) instalado
- [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)

## Como usar

1. Abra o `AutoEqApo.exe`.
2. Na primeira vez, clique em **Configurar**. Isso adiciona a linha `Include: autoeq-ui.txt` ao `config.txt` do Equalizer APO.
3. Digite o modelo do fone e clique no resultado.

O app grava apenas o arquivo `config\autoeq-ui.txt` do Equalizer APO, que aplica as mudanças na hora.

> Se você usa o Peace ou outra interface do Equalizer APO, desligue a equalização dela: as duas se somam.

## Como funciona

A lista de fones vem do índice do repositório do AutoEQ (`results/INDEX.md`) e fica em cache por 7 dias em `%LOCALAPPDATA%\AutoEqApo`. Cada perfil é o `ParametricEQ.txt` do AutoEQ, que já está no formato do Equalizer APO. Os três knobs adicionam filtros shelf/peak, e o preamp é calculado pela resposta somada de todos os filtros (biquads do RBJ Audio EQ Cookbook).

## Compilar

```powershell
dotnet publish AutoEqApo\AutoEqApo.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

## Créditos

Os perfis de equalização são do projeto [AutoEQ](https://github.com/jaakkopasanen/AutoEq), de Jaakko Pasanen, e das fontes de medição citadas em cada perfil.

## Licença

[MIT](LICENSE)
