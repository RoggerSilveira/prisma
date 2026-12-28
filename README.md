# PRISMA!

Jogar os jogos do PC no Nintendo Switch ou no celular, em casa e fora, por um menu próprio que só mostra jogos.

> Projeto em andamento. O app do Switch compila, mas **ainda não foi testado em um console**.

## O problema
Programas de transmissão costumam abrir a área de trabalho inteira. Aqui o aparelho escolhe um jogo, joga e não alcança o resto do computador.

## Partes
| Pasta | O que é |
|---|---|
| `pc/` | Menu do PC (C# e WPF): acha os jogos, monta a lista para o [Sunshine](https://github.com/LizardByte/Sunshine), protege a tela durante a transmissão |
| `vpn/` | Regras do Tailscale que limitam o celular às portas do jogo |
| `cartao-sd/` | Arquivos para o Switch desbloqueado não falar com os servidores da Nintendo |
| `testes-app/` | PC falso, para testar o app contra um PC impostor ou respostas com defeito |
| `docs/` | Revisões de ferramentas de terceiros |

O app do Switch é uma variação do [Moonlight-Switch](https://github.com/XITRIX/Moonlight-Switch) (GPL-3.0) e ficará em um repositório próprio.

## Como está
| | Situação |
|---|---|
| Menu no PC | Funciona |
| Jogar pelo iPhone (app Moonlight), em casa e pelos dados móveis | Testado |
| App próprio no Windows | Funciona em testes |
| App próprio no Switch | Compila; falta testar no console |

Segurança, testes feitos e limites conhecidos: [SEGURANCA.md](SEGURANCA.md).

## Compilar o menu do PC
Precisa do Windows 10 ou 11 com .NET Framework 4.8, que já vem no sistema.

```
cd pc
compilar.cmd
```

Sai o `PRISMA.exe`. O Sunshine é instalado à parte. O guia de instalação passo a passo ainda será escrito.

Os testes das regras de proteção: `pc\teste\regras.cmd` e depois `pc\teste\regras.exe`.

## Uso de IA
O código, os testes e os documentos foram feitos com ajuda de IA (Claude), a partir das ideias, escolhas e testes de quem mantém o projeto. Não houve auditoria independente.

## Licença
[MIT](LICENSE) para o conteúdo deste repositório. O app do Switch continua em GPL-3.0.
