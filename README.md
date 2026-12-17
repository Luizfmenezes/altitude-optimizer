<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/logo-escuro.png">
    <img src="docs/logo-claro.png" alt="Altitude Dev" width="340">
  </picture>
</p>

<h1 align="center">Altitude Optimizer</h1>

<p align="center">Desempenho, privacidade e limpeza do Windows 11 em um só lugar. Em português.</p>

<p align="center"><a href="../../releases/latest"><b>Baixar o instalador</b></a></p>

![Tela inicial do Altitude Optimizer](docs/inicio.png)

## O que ele faz

- **Perfil Altitude:** aplica os ajustes recomendados em um clique e desfaz do mesmo jeito.
- **Desempenho:** plano de energia próprio, menos esperas, menos programas em segundo plano.
- **Modo jogo:** prioriza o jogo aberto e devolve tudo ao normal quando ele fecha.
- **Privacidade:** desliga telemetria, anúncios, Copilot e Recall.
- **Atualizações:** liga, desliga ou trava a versão do Windows. Também busca drivers.
- **Aplicativos:** instala programas pela fonte oficial e remove apps que você não usa.
- **Ferramentas:** inicialização, limpeza, DNS, hosts, registro, hardware, menu do botão direito e mais.

Cada chave mostra como o Windows está de verdade, não o que você clicou por último.

| Desempenho | Aplicativos |
|---|---|
| ![Página Desempenho](docs/desempenho.png) | ![Página Aplicativos](docs/aplicativos.png) |

## Como instalar

1. Baixe o `AltitudeOptimizer-Setup.exe` na [página de versões](../../releases/latest).
2. Abra o arquivo e clique em **Instalar**.

O instalador ainda não tem assinatura digital, então o Windows pode mostrar um aviso do SmartScreen. Para continuar, clique em **Mais informações** e em **Executar assim mesmo**.

Precisa do Windows 11 de 64 bits. Não precisa instalar mais nada.

> Antes de aplicar o perfil, o programa cria um ponto de restauração. Com as atualizações automáticas desligadas, o Windows deixa de receber correções de segurança até você religar.

## Pela linha de comando

```
AltitudeOptimizer.exe /perfil                     aplica os ajustes recomendados
AltitudeOptimizer.exe /desfazer                   desfaz o último perfil
AltitudeOptimizer.exe /atualizacoes=desligar      ou ligar
AltitudeOptimizer.exe /config=arquivo.json        aplica ajustes salvos em Opções
AltitudeOptimizer-Setup.exe /S                    instala sem janela
```

O resultado fica em `C:\ProgramData\Altitude Optimizer\comando.log`.

## Compilar

Com o Visual Studio Build Tools e o .NET Framework 4.8 Developer Pack:

```
powershell -ExecutionPolicy Bypass -File compilar.ps1
```

O programa sai em `bin\AltitudeOptimizer.exe` e o instalador em `bin\setup\AltitudeOptimizer-Setup.exe`.

## Créditos e licença

Este programa é um port do [Optimizer](https://github.com/hellzerg/optimizer), de hellzerg, com interface nova e funções a mais. Segue a mesma licença, [GNU GPL 3.0](LICENSE). Os detalhes estão em [CREDITOS.md](CREDITOS.md).

Os nomes e ícones dos programas na página Aplicativos pertencem aos seus donos.
