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

- **Início:** examina o PC e diz o que vale a pena resolver. Também limpa a memória em um clique.
- **Perfis:** seis conjuntos prontos (Altitude, Jogos, Trabalho e estudo, Notebook, PC mais antigo e Privacidade). O programa indica o que combina com o seu PC, e você confere cada mudança antes de aplicar.
- **Ajustes:** 80 mudanças, cada uma com explicação: para quem serve, quando evitar e como voltar atrás.
- **Jogos:** prioriza o jogo aberto e devolve tudo ao normal quando ele fecha.
- **Limpeza:** mostra quanto cada item ocupa antes de apagar. Pode rodar sozinha toda semana.
- **Aplicativos:** instala 76 programas pela fonte oficial, atualiza os que você já tem e mostra o que abre com o Windows.
- **Internet:** acha o DNS mais rápido, testa e conserta a conexão.
- **Atualizações:** liga, desliga ou trava a versão do Windows. Também busca drivers.
- **Ferramentas:** peças do PC, programas abertos, conserto do Windows, menu do botão direito e mais.
- **Histórico:** lista tudo o que foi mudado, com um botão para desfazer.

Cada chave mostra como o Windows está de verdade, não o que você clicou por último.

| Perfis | Aplicativos |
|---|---|
| ![Tela Perfis](docs/perfis.png) | ![Tela Aplicativos](docs/aplicativos.png) |

![Explicação de um ajuste](docs/ajustes.png)

## Como instalar

1. Baixe o `AltitudeOptimizer-Setup.exe` na [página de versões](../../releases/latest).
2. Abra o arquivo e clique em **Instalar**.

O instalador ainda não tem assinatura digital, então o Windows pode mostrar um aviso do SmartScreen. Para continuar, clique em **Mais informações** e em **Executar assim mesmo**.

Precisa do Windows 11 de 64 bits. Não precisa instalar mais nada.

> Antes de aplicar um perfil, o programa cria um ponto de restauração. Você pode desligar isso na própria tela. Com as atualizações automáticas desligadas, o Windows deixa de receber correções de segurança até você religar.

## Pela linha de comando

```
AltitudeOptimizer.exe /perfil                     aplica o perfil Altitude
AltitudeOptimizer.exe /perfil=jogos               ou leve, notebook, antigo, privacidade
AltitudeOptimizer.exe /memoria                    limpa a memória
AltitudeOptimizer.exe /limpeza                    apaga sobras do Windows
AltitudeOptimizer.exe /verificar                  examina o PC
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

## Direitos

© 2026 Altitude Dev. Os nomes e ícones dos programas na tela Aplicativos pertencem aos seus donos.
