# Segurança do PRISMA!

O PRISMA! deixa um aparelho (Switch ou celular) abrir jogos de um PC. O risco óbvio: alguém usar isso para chegar ao resto do computador. Este documento conta o que foi feito contra isso, como foi testado e o que ainda falta.

## Objetivo
1. Só aparelho autorizado se conecta.
2. Aparelho autorizado só alcança jogos, nunca o Windows.
3. Um programa comum no PC não consegue trocar o PRISMA!.

## Como é protegido
| Camada | O que faz |
|---|---|
| Sunshine e firewall | Painel só no próprio PC, só as portas do jogo, só a rede de casa (e a faixa do Tailscale), sem abrir portas no roteador |
| Lista só com jogos | Não há área de trabalho nem programas; o aparelho manda um número, que nunca vira comando |
| Tela de proteção | Cobre tudo que não for o jogo e barra comandos vindos do aparelho fora dele |
| Pasta protegida | Só administrador troca o programa |
| App | Guarda a chave do PC no pareamento e recusa outro; valida nomes e tamanhos de tudo que recebe |

O modo visitante (opcional) ainda limita quais jogos abrem e por quanto tempo. A conferência é feita no PC na hora de abrir o jogo. As regras têm testes automáticos. Em 28/12, numa transmissão de verdade pelo iPhone, o jogo foi fechado quando o tempo acabou; **a recusa de um jogo bloqueado ainda não foi confirmada numa transmissão**. O modo visitante não restringe quem está sentado no PC.

## Testes feitos (28/12/2026)
Ambiente: um PC com Windows 11, com o app na versão Windows. Os testes da tabela partiram do próprio PC.

| Teste | Resultado |
|---|---|
| Sair do jogo: tecla Windows, Alt+Tab, Gerenciador de Tarefas, programa por cima, jogo minimizado ou fechado por erro, barra de tarefas | 29 tentativas, nenhuma passou (com um jogo de mentira) |
| Número ou nome de jogo inválido, inclusive com comandos no meio | Recusado, nada executado |
| Painel do Sunshine pela rede / sem login | Recusado |
| Lista e abertura de jogo sem estar pareado | Recusado |
| Catálogo e configuração corrompidos no PC | O programa não travou e refez o catálogo |
| PC impostor contra o app, com outro certificado | Recusado, nenhum pedido protegido chegou a ele |
| PC "invadido" mandando caminhos para fora da pasta, nome de executável, tamanhos falsos, pacote cortado, JSON e XML ruins | O app não fechou nem gravou fora da pasta dele |
| Trocar o programa, plantar arquivo, renomear a pasta, devolver permissão a si mesmo (sem admin) | Barrado |
| Lista adulterada para rodar comando como administrador na hora de trancar | Recusada ou limpa |
| De um celular, pelos dados móveis, com a VPN e as regras de acesso (28/12) | O jogo abriu; a página do painel do Sunshine não carregou |

## O que os testes acharam
- Um programa podia ficar na frente do jogo, e um clique em outro monitor não devolvia o foco. Corrigido.
- A pasta do programa podia ser reescrita por qualquer programa. Corrigido.
- A primeira correção disso era fraca (o usuário continuava dono dos arquivos). Pega na revisão, antes de ser aplicada.
- Segunda revisão do código: o app conectava mesmo sem conseguir fixar a chave do PC; a tela "Este PC" dizia "trancada" sem olhar o firewall e podia reaproveitar uma lista de uma tentativa anterior. Os três foram corrigidos.

## Limites conhecidos
- O jogo roda no usuário do Windows de quem joga. Um usuário separado, sem administrador, seria mais forte.
- Uma notificação do Windows apareceu por 0,3 s durante o carregamento.
- O navegador da sobreposição da Steam roda dentro do jogo, e a proteção não o enxerga.
- A porta HTTP do Sunshine mostra o nome do PC e o endereço local a quem está na rede.
- Nada disso segura um programa que já tenha virado administrador.

## Ainda não testado
- Repetir os testes do app no Switch de verdade. Se a biblioteca de segurança de lá não souber fixar a chave do PC, o app agora recusa a conexão em vez de seguir sem conferir; isso precisa ser visto no console.
- Ataques a partir de um segundo aparelho: só foi conferido que o painel não abre pela VPN.
- Pareamento sem o código e tentativa de adivinhar o código (hoje confiamos no Sunshine).
- Jogos com antitrapaça junto da proteção.

## Sobre quem testou
O código e os testes foram feitos com ajuda de IA (Claude). Não é uma auditoria independente. Se achar uma falha, abra um aviso no repositório.
