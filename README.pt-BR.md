<p align="center"><img src="pc/prisma.png" width="128" alt="Logo do PRISMA!"></p>
<h1 align="center">PRISMA!</h1>
<h3 align="center">Jogue os jogos do PC de qualquer lugar sem entregar o PC.</h3>
<p align="center">No celular ou no Nintendo Switch, por um menu com cara de console que só mostra jogos.</p>
<p align="center"><a href="README.md">English</a> · <a href="docs/INSTALL.pt-BR.md">Guia de instalação</a> · <a href="docs/VPN.pt-BR.md">Fora de casa (VPN)</a> · <a href="SEGURANCA.md">Segurança</a></p>

> Em andamento. O app do Switch compila, mas **ainda não foi testado em um console**.

## Por quê
Transmitir um jogo do PC costuma entregar o PC inteiro junto: quando o jogo fecha ou trava, quem está com o aparelho cai na área de trabalho, com seus arquivos, navegador e contas. O PRISMA! foi feito para fechar essa brecha. O aparelho só recebe uma lista de jogos, a tela é tapada quando outra coisa apareceria, e de fora de casa o celular só alcança as portas do jogo. Não houve auditoria independente; veja os [limites conhecidos](SEGURANCA.md#limites-conhecidos).

## O programa do PC
Um menu para o PC (C# e WPF). Ele acha os jogos da Steam e os das pastas que você escolher, entrega a lista ao [Sunshine](https://github.com/LizardByte/Sunshine) e tapa a tela quando algo que não é o jogo apareceria na transmissão.

![Início no PC](docs/img/pc-home.jpg)
![Biblioteca no PC](docs/img/pc-library.jpg)

| Escolher os jogos | Preparar o PC |
|---|---|
| ![Ajustes de jogos](docs/img/pc-games.jpg) | ![Este PC](docs/img/pc-this-pc.jpg) |

## Modo visitante
Vai emprestar o aparelho para uma criança ou um amigo? Escolha quais jogos abrem e por quanto tempo. O resto o PC recusa, e quem joga é avisado antes de o tempo acabar. Para quem está no PC, nada muda.

![Ajustes do modo visitante](docs/img/pc-guest.jpg)

## O app do Switch
Uma variação do [Moonlight-Switch](https://github.com/XITRIX/Moonlight-Switch) (GPL-3.0) com a mesma cara. **[Código-fonte](https://github.com/RoggerSilveira/PRISMA-Switch)**, ainda não testado em um console. As imagens abaixo são da versão de teste no Windows.

![Início no app](docs/img/app-home.jpg)
![Biblioteca no app](docs/img/app-library.jpg)

## Como está
| | |
|---|---|
| Menu no PC | Funciona |
| iPhone (app Moonlight), em casa e pelos dados móveis | Testado |
| Android (app Moonlight) | Mesmos passos; deve funcionar, ainda não testado |
| App do Switch, versão de teste no Windows | Funciona nos testes |
| App do Switch, no console | Compila; ainda não testado |

## Como baixar
Ainda não há um programa pronto para baixar. Você compila o do PC com um comando, sem instalar nada além do Windows 10/11:

```
git clone https://github.com/RoggerSilveira/prisma.git
cd prisma\pc
compilar.cmd
```

Sem Git, use **Code → Download ZIP** no GitHub. Depois siga o [guia de instalação](docs/INSTALL.pt-BR.md): Sunshine, programa do PC, celular, jogar fora de casa e Switch.

## Pastas
| Pasta | O que tem |
|---|---|
| `pc/` | Programa do PC e as regras de proteção, com testes |
| `vpn/` | Regras do Tailscale que limitam o celular às portas do jogo |
| `cartao-sd/` | Arquivos para o Switch desbloqueado não falar com os servidores da Nintendo |
| `testes-app/` | PC falso, para testar o app contra um impostor ou respostas com defeito |
| `docs/` | Guias, imagens e revisões de ferramentas de terceiros |

## Uso de IA
Código, testes e documentos foram feitos com ajuda de IA (Claude), a partir das ideias, escolhas e testes de quem mantém o projeto. Não houve auditoria independente.

## Licença e créditos
[MIT](LICENSE) para este repositório. O app do Switch continua em GPL-3.0. O PRISMA! usa o [Sunshine](https://github.com/LizardByte/Sunshine), o [Moonlight](https://moonlight-stream.org) e o [Tailscale](https://tailscale.com), e não tem ligação com eles nem com a Nintendo. As capas e artes nas imagens pertencem às editoras dos jogos.
