# Assassin's Creed (2007) – Tradução PT-BR: instalador

Código-fonte do instalador da tradução PT-BR do primeiro Assassin's Creed para PC (versão Steam).
Está aqui para qualquer pessoa conferir o que o instalador faz e compilar a própria cópia.

## O que o instalador faz
- Lê e grava **somente** os arquivos `.forge` da pasta do jogo. Não acessa a internet, o registro (exceto para *ler* onde
  a Steam está instalada) nem outros arquivos.
- Antes de alterar, guarda o original em `<arquivo>.forge.bak`. **Desinstalar** devolve esses originais.
- Cada parte alterada é conferida por SHA-1: se a versão do jogo for diferente, ou se o resultado não bater, nada é
  instalado e os arquivos voltam ao original.

## Arquivos
| Arquivo | Conteúdo |
|---|---|
| `src/Installer.cs` | Todo o código do instalador (C#, um arquivo só) |
| `ptbr.patch` | Dados da tradução: textos em português + somas SHA-1 das partes do jogo. Não é código. |
| `Instalar.bat` / `Desinstalar.bat` | Rodam o `AC1_PTBR.exe` na pasta onde estão (pedem administrador) |
| `compilar.bat` | Compila os dois .exe |
| `admin.manifest` | Faz o `AC1_PTBR_Instalador.exe` pedir administrador (o jogo fica em Arquivos de Programas) |

## Compilar você mesmo
Não precisa instalar nada: o compilador C# (`csc.exe`) já vem com o .NET Framework 4 do Windows 10/11.
Execute `compilar.bat`. Ele gera:
- `AC1_PTBR_Instalador.exe`: versão com janela (escolher a pasta do jogo, instalar e desinstalar);
- `AC1_PTBR.exe`: versão de console, usada pelos `.bat`.

O compilador grava data e identificadores aleatórios no .exe, então a sua cópia não terá o mesmo hash que a publicada,
mas faz exatamente o mesmo.

## Conferir o .exe publicado
Programas .NET podem ser abertos no [ILSpy](https://github.com/icsharpcode/ILSpy) (gratuito), que mostra o código
praticamente igual ao de `src/Installer.cs`.

## Como usar
- **Com janela:** execute `AC1_PTBR_Instalador.exe`, escolha a pasta do jogo (onde está `DataPC.forge`) e clique em
  **Instalar / atualizar**.
- **Na pasta do jogo:** copie `AC1_PTBR.exe`, `Instalar.bat` e `Desinstalar.bat` para a pasta do jogo e execute o `.bat`.

Feche o jogo antes. São necessários cerca de 6 GB livres para os backups.
