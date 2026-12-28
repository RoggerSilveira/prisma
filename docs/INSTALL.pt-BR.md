# Guia de instalação

[English](INSTALL.md) · [Voltar ao projeto](../README.pt-BR.md)

## O que precisa
- PC com Windows 10 ou 11 que rode os seus jogos
- [Sunshine](https://github.com/LizardByte/Sunshine/releases) (faz a transmissão)
- Celular com o app Moonlight, ou um Switch desbloqueado

## 1. Sunshine
1. Instale pelo link acima. Se ele oferecer o driver de controle virtual, instale: sem ele o controle não funciona.
2. Abra `https://localhost:47990` no PC e crie um usuário e uma senha forte. O navegador avisa sobre o certificado; nesse endereço local é esperado.
3. **Não** abra portas no roteador.

## 2. PRISMA! no PC
1. Compile: rode `pc\compilar.cmd`.
2. Copie o `PRISMA.exe` para uma pasta só dele, por exemplo `C:\prisma\pc`. Se houver outras coisas nela, o passo 5 recusa.
3. Abra. Na primeira vez aparecem os ajustes. Os jogos da Steam entram sozinhos; para os outros, use **Adicionar pasta** ou **Adicionar um jogo**. Clique em uma capa para escondê-la. Depois, **Salvar e começar**.
4. Abra os ajustes de novo (engrenagem) e vá em **Este PC**.
5. Use os três botões, aceitando os pedidos do Windows:
   - **Trancar**: a lista do Sunshine vira só jogos, a área de trabalho sai, o painel só abre no PC, e só a rede de casa e o Tailscale conectam.
   - **Proteger**: só um administrador troca o PRISMA!.
   - **Ligar**: jogos novos entram quando você entra no Windows.

Depois de atualizar o Sunshine, confira essa tela de novo.

## 3. Celular em casa
1. Instale o **Moonlight** pela loja (testado no iPhone; no Android ainda não).
2. No mesmo Wi-Fi, escolha o seu PC (ou digite o endereço local).
3. O Moonlight mostra um código. Digite em `https://localhost:47990/pin` no PC.
4. Escolha um jogo. Para voltar ao menu, segure **Back + Start**. Para terminar, feche o jogo ou encerre a sessão no Moonlight.

## 4. Fora de casa (Tailscale)
O Tailscale cria uma rede só sua entre os aparelhos, sem abrir portas.
1. Ligue a verificação em duas etapas na conta com que vai entrar (Google, Microsoft, GitHub ou Apple).
2. Instale o [Tailscale](https://tailscale.com/download) no PC e no celular, com a mesma conta.
3. No [painel](https://login.tailscale.com/admin):
   - **Access controls**: cole [`vpn/tailscale-regras.hujson`](../vpn/tailscale-regras.hujson) no lugar de tudo, com os dois endereços dos seus aparelhos (aparecem em *Machines*). Salve.
   - **Settings → Device management**: ligue *Device approval*.
   - **Machines → o seu PC**: *Disable key expiry*, para ele não sair da rede com você fora.
4. No celular, desligue o Wi-Fi, adicione o PC no Moonlight pelo endereço do Tailscale e jogue.
5. Confira: `https://<endereço do PC no Tailscale>:47990` **não** pode abrir no celular.

Comece com 720p e 10 Mbps, cerca de 4,5 GB de dados móveis por hora. O PC precisa estar ligado e acordado.

## 5. Nintendo Switch (desbloqueado)
**O app ainda não foi publicado nem testado em um console.** O que há hoje são os arquivos do cartão SD:
- `cartao-sd/atmosphere/hosts/` → `atmosphere/hosts/` no cartão: bloqueia os servidores da Nintendo.
- `cartao-sd/exosphere.ini` → raiz do cartão: esconde os dados de série do console dos serviços online.

Faça uma cópia do cartão antes. São para o Atmosphère.

## Problemas
| O que acontece | O que tentar |
|---|---|
| O celular não acha o PC | Mesmo Wi-Fi, Sunshine ligado, ou digite o endereço |
| Os botões não funcionam no jogo | Instale o driver de controle do Sunshine; no Moonlight, ligue os controles na tela |
| "Já em execução" ou a tela fica tapada | Há uma sessão aberta: encerre no Moonlight ou feche o jogo |
| "Proteger" recusa a pasta | O PRISMA! não está sozinho na pasta (passo 2.2) |
| O navegador avisa no painel do Sunshine | Esperado em `localhost` |

## Desfazer
- **Este PC → Desfazer** devolve o Sunshine e as permissões; **Desligar** tira a lista automática.
- Tailscale e Sunshine saem por *Aplicativos instalados*.
