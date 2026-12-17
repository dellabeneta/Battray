<img src="docs/img/logo.png" width="96" alt="Ícone do Battray">

# Battray

**Português** · [English](README.en.md)

Mostra na bandeja do Windows a bateria do mouse **Logitech PRO X Superlight 2** e do teclado **AULA F75**, sem precisar do G HUB nem do driver da AULA.

![Ícones da bandeja em cada estado](docs/img/tray-icons.png)

Cada dispositivo tem um ícone, e a cor indica o nível:

| Cor | Significado |
|---|---|
| Branco | acima de 50% |
| Amarelo | 21 a 50% |
| Vermelho | até 20% |
| Verde | carregando |
| Cinza | sem leitura |

## Como usar

- **Parar o mouse sobre o ícone:** mostra a porcentagem, o status e a legenda das cores.
- **Clicar com o botão esquerdo:** lê a bateria na hora. Sem clicar, a leitura acontece a cada 2 minutos.
- **Clicar com o botão direito:** abre o menu com a hora da última leitura, *Atualizar agora*, *Iniciar com o Windows* e *Sair*.

Há também uma versão de terminal, que lê uma vez e sai:

```
> Battray-cli.exe
Superlight 2: 89% (descarregando)
AULA F75: 88% (descarregando)
```

## Dispositivos compatíveis

| Dispositivo | Conexão | USB (VID:PID) |
|---|---|---|
| Logitech PRO X Superlight 2 | receptor LIGHTSPEED | `046D:C547` |
| Logitech PRO X Superlight 2 | cabo USB | `046D:C094` |
| AULA F75 | dongle 2.4 GHz | `3554:FA09` |
| Qualquer teclado/mouse Bluetooth LE com serviço de bateria (testado: Royal Kludge RK100, Rapoo MT760 Pro) | Bluetooth | declarado em `devices.json` (veja abaixo) |

O F75 só é lido com a chave em **2.4 GHz**. Os modos Bluetooth e cabo não são suportados. Outros modelos das mesmas marcas não foram testados.

### Dispositivos Bluetooth

Pareie o aparelho no Windows e crie `%APPDATA%\Battray\devices.json` com o início do nome que aparece em Configurações › Bluetooth:

```json
[
  { "name": "RK100", "bluetoothName": "RK100", "kind": "keyboard" },
  { "name": "Meu mouse", "bluetoothName": "Rapoo", "kind": "mouse" }
]
```

O ícone só aparece para dispositivos presentes no PC. O Windows não informa se um aparelho Bluetooth está carregando, então o Battray só mostra o nível, com as cores por faixa (sem verde). Em carga o firmware costuma mostrar um nível falso (Rapoo 0%, RK100 100%): quando o Windows marca o nível como inválido, o ícone fica cinza com "nível indisponível".

## Compilar

Você precisa do Windows 64 bits e do [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/dellabeneta/Battray.git
cd Battray
dotnet publish Battray.Tray -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o dist
dotnet publish Battray.Cli -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o dist
```

Use os executáveis da pasta `dist`. Para rodar em outro PC, instale nele o .NET 8 Desktop Runtime ou compile com `--self-contained true`, que gera um arquivo maior e sem dependências.

## Aviso do Windows ao abrir

Ao abrir os executáveis da página de Releases pela primeira vez, o Windows pode mostrar a mensagem **"O Windows protegeu o computador"**. Ela aparece porque os arquivos não têm assinatura digital.

O Battray é um projeto pequeno, feito para uso pessoal, e o custo de um certificado de assinatura não faria sentido para ele.

Para abrir mesmo assim, clique em **Mais informações** e depois em **Executar assim mesmo**. Se preferir não confiar em um executável pronto, o código está todo aqui e você pode compilar o seu, como explicado acima.

## Perguntas comuns

**Um ícone fica cinza logo depois do login.** O dispositivo provavelmente está dormindo ou o dongle ainda não respondeu. O Battray tenta de novo a cada 5 segundos, até 12 vezes, e depois a cada 2 minutos.

**O F75 para em 99% no cabo.** É como o teclado informa a carga. No nosso teste, ele só passou a 100% depois de tirar e recolocar o cabo.

**Não vejo os ícones.** O Windows 11 esconde ícones novos na setinha `^`. Arraste-os para a barra de tarefas para deixá-los sempre visíveis.

## Documentação

- [Protocolo de bateria do AULA F75](docs/protocolo-aula-f75.md): como a leitura foi descoberta e o formato das mensagens.
- [Guia de desenvolvimento](docs/desenvolvimento.md): organização do código e como adicionar um dispositivo.

## Licença

[MIT](LICENSE). A leitura USB usa a biblioteca [HidSharp](https://www.nuget.org/packages/HidSharp), de licença Apache 2.0.

Projeto independente, sem vínculo com a Logitech ou a AULA. As marcas pertencem aos seus donos.
