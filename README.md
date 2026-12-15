<img src="docs/img/logo.png" width="96" alt="Ícone do Battray">

# Battray

**Português** · [English](README.en.md)

Mostra na bandeja do sistema a bateria de mouses e teclados sem fio, sem precisar do G HUB nem do driver da AULA:

- **Windows:** mouse **Logitech PRO X Superlight 2** e teclado **AULA F75**.
- **Linux (Ubuntu):** teclado **Logitech K235**. O mouse **Logitech M170** é reconhecido, mas não informa a bateria.

![Ícones da bandeja em cada estado](docs/img/tray-icons.png)

Cada dispositivo tem um ícone, e a cor indica o nível:

| Cor | Significado |
|---|---|
| Branco | acima de 50% |
| Amarelo | 21 a 50% |
| Vermelho | até 20% |
| Verde | carregando |
| Cinza | sem leitura |

## Como usar no Windows

- **Parar o mouse sobre o ícone:** mostra a porcentagem, o status e a legenda das cores.
- **Clicar com o botão esquerdo:** lê a bateria na hora. Sem clicar, a leitura acontece a cada 2 minutos.
- **Clicar com o botão direito:** abre o menu com a hora da última leitura, *Atualizar agora*, *Iniciar com o Windows* e *Sair*.

Há também uma versão de terminal, que lê uma vez e sai:

```
> Battray-cli.exe
Superlight 2: 89% (descarregando)
AULA F75: 88% (descarregando)
```

## Como usar no Linux

Clique no ícone para abrir o menu, com a leitura de cada dispositivo, a hora da última leitura, *Atualizar agora*, *Iniciar com o sistema* e *Sair*. A leitura também acontece a cada 2 minutos.

Dispositivos que informam só um nível aproximado, como o K235, aparecem sem porcentagem: o ícone fica vermelho nos níveis crítico e baixo, e branco nos demais.

Para instalar, gere o pacote `.deb` como explicado em [Compilar](#linux).

## Dispositivos compatíveis

| Dispositivo | Conexão | USB (VID:PID) | Validado em | Leitura |
|---|---|---|---|---|
| Logitech PRO X Superlight 2 | receptor LIGHTSPEED | `046D:C547` | Windows | porcentagem |
| Logitech PRO X Superlight 2 | cabo USB | `046D:C094` | Windows | porcentagem |
| AULA F75 | dongle 2.4 GHz | `3554:FA09` | Windows | porcentagem |
| Logitech K235 | receptor Nano | `046D:C534` (teclado `4023`) | Ubuntu 26.04 | nível aproximado |
| Logitech M170 | receptor Nano | `046D:C534` (mouse `4054`) | Ubuntu 26.04 | não informa a bateria |

O F75 só é lido com a chave em **2.4 GHz**. Os modos Bluetooth e cabo não são suportados. Outros modelos das mesmas marcas não foram testados.

O M170 não tem nenhum recurso de bateria no protocolo da Logitech, então nenhuma leitura é possível. O K235 e o M170 só são lidos no Linux. O Superlight 2 e o F75 não foram testados no Linux, onde a leitura deles exige permissão de acesso aos dispositivos `/dev/hidraw*`.

## Compilar

### Windows

Você precisa do Windows 64 bits e do [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```powershell
git clone https://github.com/dellabeneta/Battray.git
cd Battray
dotnet publish Battray.Tray -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o dist
dotnet publish Battray.Cli -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o dist
```

Use os executáveis da pasta `dist`. Para rodar em outro PC, instale nele o .NET 10 Desktop Runtime ou compile com `--self-contained true`, que gera um arquivo maior e sem dependências.

### Linux

Você precisa do .NET 10 SDK. No Ubuntu 26.04:

```bash
sudo apt install dotnet-sdk-10.0
git clone https://github.com/dellabeneta/Battray.git
cd Battray
packaging/linux/build-deb.sh
sudo apt install ./dist/battray_*_amd64.deb
```

Depois, abra o **Battray** pelo menu de aplicativos. O pacote já leva o .NET junto e serve para PCs de 64 bits (amd64). Para remover, use `sudo apt remove battray`.

Para ler uma vez no terminal, sem instalar: `dotnet run --project Battray.Cli`.

## Aviso do Windows ao abrir

Ao abrir os executáveis da página de Releases pela primeira vez, o Windows pode mostrar a mensagem **"O Windows protegeu o computador"**. Ela aparece porque os arquivos não têm assinatura digital.

O Battray é um projeto pequeno, feito para uso pessoal, e o custo de um certificado de assinatura não faria sentido para ele.

Para abrir mesmo assim, clique em **Mais informações** e depois em **Executar assim mesmo**. Se preferir não confiar em um executável pronto, o código está todo aqui e você pode compilar o seu, como explicado acima.

## Perguntas comuns

**Um ícone fica cinza logo depois do login.** O dispositivo provavelmente está dormindo ou o dongle ainda não respondeu. O Battray tenta de novo a cada 5 segundos, até 12 vezes, e depois a cada 2 minutos.

**O F75 para em 99% no cabo.** É como o teclado informa a carga. No nosso teste, ele só passou a 100% depois de tirar e recolocar o cabo.

**Não vejo os ícones no Windows.** O Windows 11 esconde ícones novos na setinha `^`. Arraste-os para a barra de tarefas para deixá-los sempre visíveis.

**Não vejo os ícones no Linux.** O GNOME precisa da extensão *AppIndicator*, que já vem ativa no Ubuntu.

## Documentação

- [Protocolo de bateria do AULA F75](docs/protocolo-aula-f75.md): como a leitura foi descoberta e o formato das mensagens.
- [Guia de desenvolvimento](docs/desenvolvimento.md): organização do código e como adicionar um dispositivo.

## Licença

[MIT](LICENSE). A leitura USB usa a biblioteca [HidSharp](https://www.nuget.org/packages/HidSharp), de licença Apache 2.0. O aplicativo para Linux usa o [Avalonia](https://avaloniaui.net), de licença MIT.

Projeto independente, sem vínculo com a Logitech ou a AULA. As marcas pertencem aos seus donos.
