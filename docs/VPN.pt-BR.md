# Jogar fora de casa (Tailscale)

[English](VPN.md) · [Guia de instalação](INSTALL.pt-BR.md)

O [Tailscale](https://tailscale.com) cria uma rede só entre os seus aparelhos. Nada é aberto no roteador, e as regras abaixo deixam o celular alcançar **só o jogo** no PC. Os nomes dos menus no site do Tailscale podem mudar com o tempo.

## 1. Conta
O Tailscale usa uma conta que você já tem (Google, Microsoft, GitHub ou Apple). **Ligue antes a verificação em duas etapas nessa conta** e guarde os códigos de recuperação fora do celular.

## 2. PC
1. Baixe em <https://tailscale.com/download> e instale.
2. Clique no ícone do Tailscale perto do relógio (pode estar na setinha `^`), escolha **Log in** e entre.

## 3. Celular
Instale o **Tailscale** pela loja, entre com a **mesma conta** e aceite a VPN. Deixe conectado.

## 4. Ache os dois endereços
Abra <https://login.tailscale.com/admin/machines>. Anote o endereço que começa com `100.` do PC e o do celular.

## 5. Cole as regras de acesso
1. Abra <https://login.tailscale.com/admin/acls> e mude para o editor **JSON**.
2. Guarde uma cópia do que está lá, caso queira voltar.
3. Selecione tudo (`Ctrl+A`), cole o texto abaixo, **troque `100.0.0.1` pelo endereço do PC e `100.0.0.2` pelo do celular** e clique em **Save**.

```json
// PRISMA!: o celular so alcanca o jogo no PC. Todo o resto fica bloqueado.
{
  "hosts": {
    "pc":      "100.0.0.1",
    "celular": "100.0.0.2",
  },
  "grants": [
    {
      "src": ["celular"],
      "dst": ["pc"],
      "ip":  ["tcp:47984", "tcp:47989", "tcp:48010", "udp:47998-48010"],
    },
  ],
  // Se um dia uma mudanca abrir o que nao deve, o Tailscale recusa salvar.
  "tests": [
    {
      "src":    "celular",
      "proto":  "tcp",
      "accept": ["pc:47984", "pc:47989", "pc:48010"],
      "deny":   ["pc:47990", "pc:445", "pc:135", "pc:3389"],
    },
    { "src": "pc", "proto": "tcp", "deny": ["celular:80", "celular:443"] },
  ],
}
```

Essas regras substituem o padrão "tudo fala com tudo". Se usa o Tailscale para outras coisas, acrescente as regras delas. Um segundo celular precisa de uma linha própria em `hosts` e do nome em `src`.

## 6. Mais dois ajustes
- **Settings → Device management → Device approval:** aparelho novo só entra se você aprovar.
- **Machines → o seu PC → `...` → Disable key expiry:** sem isso, o PC sai da rede depois de alguns meses, talvez com você fora.

## 7. Teste
1. Deixe o PC ligado e acordado.
2. No celular, **desligue o Wi-Fi** e confira se o Tailscale está conectado.
3. No Moonlight, adicione um PC com o endereço `100.` dele e abra um jogo leve. Se pedir um código, digite em `https://localhost:47990/pin` no PC.
4. No navegador do celular, abra `https://<endereço 100. do PC>:47990`. **Não pode carregar.**

Comece com 720p e 10 Mbps, cerca de 4,5 GB de dados móveis por hora.

## Problemas
| O que acontece | O que tentar |
|---|---|
| Mensagem vermelha ao salvar | Confira os dois endereços e se o texto foi colado inteiro |
| O Moonlight não conecta | Tailscale conectado nos dois? PC acordado? Sunshine ligado? Endereços certos nas regras? |
| Conectava e parou | Veja se a chave do PC venceu (passo 6) |
