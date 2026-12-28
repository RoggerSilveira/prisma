# Revisão do tailscale-nx (28/12/2026)

Fonte: github.com/UnderwaterOverground/tailscale-nx, commit 85f01e5 (versão 1.5.0). Leitura parcial; nada foi compilado nem executado.

## Projeto
137 commits de 07/10/2026 a 11/12/2026, 136 de um único autor. Não oficial. GPL-2.0+ (parte Rust BSD-3).

## O que foi visto
- Endereço fixo principal: controlplane.tailscale.com. Nas buscas não apareceu envio de dados a terceiros.
- Atualização: consulta o GitHub para saber se há versão nova; pode ser desligada.
- Escreve no console só em config/tailscale-nx e no arquivo hosts do Atmosphère.
- hosts: mexe apenas no próprio bloco, recusa nomes com "nintendo", não cria o arquivo. `magicdns=off` evita mexer nele.
- Entrada pela rede: segue as regras (ACL) do Tailscale.
- Chave do aparelho: texto puro no cartão SD (config/tailscale-nx/state).
- Roda como módulo de sistema com acesso total ao console.
- Desliga sozinho depois de 3 inicializações que terminam em menos de 3 min.

## Segunda leitura (mesmo dia)
Certificados: biblioteca rustls com a lista de autoridades da Mozilla, sem atalho para aceitar certificado inválido nas buscas feitas. Recebimento de arquivos (Taildrop): nomes bem conferidos, mas vem ligado. Os comandos do módulo (estado, link de login, pausar, parar) podem ser chamados por outros homebrews do console.

## Não revisado
O núcleo de rede em Rust, as primitivas de criptografia e, por dentro, a interceptação de conexões (só a regra de quem é interceptado). Não conferido se o zip publicado corresponde ao código.

## Para usar
1. Copiar o cartão SD e o arquivo hosts antes.
2. `magicdns=off`; no app, usar o endereço 100.x do PC.
3. Entrar pelo link/QR, sem auth_key. Não ativar sys-ftpd. Pôr `taildrop=off`.
4. Regras do Tailscale: o Switch só alcança as portas do jogo; ninguém alcança o Switch.
5. Perdeu o console ou o cartão: remover o aparelho no Tailscale.
6. Se der problema: apagar atmosphere/contents/4200000000005453/flags/boot2.flag no cartão.
