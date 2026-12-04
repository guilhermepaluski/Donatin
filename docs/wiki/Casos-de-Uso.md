# Casos de Uso

## Atores

| Ator | Quem é |
|---|---|
| **Visitante** | Qualquer pessoa sem login: navega pelas campanhas e perfis públicos |
| **Doador** | Usuário logado que doa para campanhas de outras pessoas ou anuncia um item que tem para doar |
| **Receptor** | Usuário logado (pessoa ou instituição com CNPJ) dono de uma campanha, ou que pede um item anunciado |

A mesma conta pode ser Doador e Receptor ao mesmo tempo.

## Diagrama

```mermaid
flowchart LR
    V(["Visitante"])
    D(["Doador"])
    R(["Receptor"])

    subgraph Donatin
        UC01(["UC01 Criar conta"])
        UC02(["UC02 Fazer login"])
        UC021(["UC02.1 Recuperar a senha"])
        UC03(["UC03 Buscar campanhas"])
        UC04(["UC04 Ver perfil público"])
        UC05(["UC05 Editar perfil"])
        UC06(["UC06 Criar campanha"])
        UC07(["UC07 Doar e agendar"])
        UC08(["UC08 Recusar data do agendamento"])
        UC09(["UC09 Propor nova data"])
        UC10(["UC10 Confirmar recebimento"])
        UC11(["UC11 Editar ou cancelar doação"])
        UC12(["UC12 Acompanhar doações e notificações"])
        UC13(["UC13 Encontrar instituições"])
        UC14(["UC14 Acompanhar o impacto"])
        UC15(["UC15 Anunciar um item"])
        UC16(["UC16 Buscar e pedir um item"])
    end

    V --- UC01 & UC02 & UC021 & UC03 & UC04 & UC13 & UC14 & UC16
    D --- UC05 & UC07 & UC08 & UC09 & UC11 & UC12 & UC14 & UC15
    R --- UC05 & UC06 & UC08 & UC09 & UC10 & UC11 & UC12 & UC14 & UC16
```

## Descrição

### UC01 — Criar conta (RF01, RF12)
- **Ator:** Visitante
- **Fluxo principal:** preenche nome (ou razão social), e-mail, senha, telefone, cidade e estado e, se for instituição, também o CNPJ e o endereço (opcional) → a conta é criada e o usuário já entra logado.
- **Alternativos:** e-mail ou CNPJ já cadastrados → mensagem "Este e-mail já está cadastrado." (409). Campos inválidos → mensagem no próprio campo.

### UC02 — Fazer login (RF02)
- **Ator:** Visitante
- **Fluxo principal:** informa e-mail e senha → recebe o token e é levado para a Home, já logado.
- **Alternativo:** credenciais erradas → "Credenciais inválidas." (401), sem dizer se o erro foi no e-mail ou na senha. Esqueceu a senha → UC02.1.

### UC02.1 — Recuperar a senha (RF03)
- **Ator:** Visitante
- **Fluxo principal:** no login clica em "Esqueci minha senha" → informa o e-mail → recebe um e-mail com o link "Redefinir minha senha" → o link abre a tela de nova senha → digita e confirma a nova senha (mesmas regras do cadastro) → a senha é trocada e ele entra com a nova.
- **Alternativos:** e-mail não cadastrado → a tela mostra a mesma mensagem ("Se esse e-mail estiver cadastrado…"), para não revelar quais contas existem. Link usado de novo, com mais de 30 minutos ou adulterado → "Link inválido ou expirado. Peça um novo." Falha no envio do e-mail → 503 com a mensagem para tentar mais tarde.

### UC03 — Buscar campanhas (RF07, RF08, RN14)
- **Ator:** Visitante, Doador
- **Fluxo principal:** abre Campanhas, filtra por categoria ou digita uma palavra-chave → vê só as campanhas ativas, dentro do prazo e sem a meta atingida, 30 por página. Na Home aparecem as campanhas mais perto da meta.

### UC04 — Ver perfil público (RF13, RF14, RF23)
- **Ator:** Visitante, Doador
- **Fluxo principal:** clica no dono de uma campanha → vê nome, cidade, "sobre mim" e campanhas. Se for instituição, vê também o botão de ligar (`tel:`) e o endereço com o link "Ver no mapa".

### UC05 — Editar perfil (RF04)
- **Ator:** Doador, Receptor
- **Fluxo principal:** em Meu perfil, altera os dados → salva.

### UC06 — Criar campanha (RF10, RF11)
- **Ator:** Receptor
- **Pré-condição:** estar logado.
- **Fluxo principal:** informa título, descrição, categoria, produto, meta, prazo e como quer receber (Coleta, Entrega ou os dois). Se recebe por Entrega, informa o endereço de entrega → a campanha é publicada.
- **Alternativos:** prazo no passado, meta ≤ 0 ou endereço incompleto → erro de validação.

### UC07 — Doar e agendar (RF05, RF16, RF17)
- **Ator:** Doador
- **Pré-condição:** campanha ativa, no prazo, sem a meta atingida e de outra pessoa.
- **Fluxo principal:** informa a quantidade, escolhe Coleta ou Entrega (quando a campanha aceita os dois), informa o endereço de retirada (se Coleta) e a data/hora → a doação nasce **Pendente** com o agendamento **Confirmado**, e o receptor é notificado.
- **Alternativos:** própria campanha, campanha encerrada/expirada/com meta atingida, data no passado, anônimo + coleta → 400 com a mensagem do motivo.

### UC08 — Recusar a data do agendamento (RF19, RN08)
- **Ator:** Receptor (dono da campanha). Nos pedidos de itens, é o dono do anúncio (Doador).
- **Fluxo principal:** antes da data prevista, recusa o agendamento informando (opcionalmente) o motivo → o agendamento fica **Recusado** e o doador é notificado para propor outra data.
- **Alternativos:** data já passou, ou já recusado → 400.

### UC09 — Propor nova data (RF16, RN05)
- **Ator:** Doador. Nos pedidos de itens, é quem pediu (Receptor).
- **Fluxo principal:** escolhe uma nova data futura → o **mesmo** agendamento volta a **Confirmado** (nunca há dois agendamentos para a mesma doação) e o receptor é notificado.

### UC10 — Confirmar recebimento (RF20)
- **Ator:** Receptor
- **Fluxo principal:** confirma que recebeu → a doação vira **Concluída**, a quantidade é somada ao arrecadado da campanha e o doador é notificado.
- **Alternativos:** quem não é dono → 403. Doação não pendente → 400.

### UC11 — Editar ou cancelar doação (RF09)
- **Ator:** Doador (editar) · Doador ou Receptor (cancelar)
- **Fluxo principal (editar):** enquanto a doação está **Pendente**, o doador clica em "Editar doação" no card → o formulário da doação abre já preenchido → altera quantidade, observação, método (se a campanha aceita Coleta ou Entrega), endereço de retirada ou anonimato → a doação continua **Pendente** e o receptor é notificado. A data não é editada aqui: ela muda pelo reagendamento (UC09).
- **Fluxo principal (cancelar):** enquanto a doação está **Pendente**, cancela → a doação vira **Cancelada**, o agendamento é recusado e a outra parte é notificada.
- **Alternativos (editar):** quem não é o doador → 403. Doação não pendente ou campanha encerrada/expirada → 400. Coleta sem endereço ou anônima → 400. Ao trocar Coleta por Entrega, o endereço de retirada é apagado (LGPD).

### UC12 — Acompanhar doações e notificações (RF18, RF21, RF24, RF25, RF26)
- **Ator:** Doador, Receptor
- **Fluxo principal:** na página Doações vê as doações que fez e as recebidas nas suas campanhas, com status e agendamento. O sininho mostra quantas notificações não lidas existem; abrir uma marca como lida e leva para a página Doações ou, se for de um anúncio, para "Anúncios e pedidos".

### UC13 — Encontrar instituições (RF13)
- **Ator:** Visitante, Doador
- **Fluxo principal:** abre "Instituições" no menu → vê as instituições cadastradas (quem tem CNPJ), primeiro as que têm campanhas ativas → pode buscar por nome, cidade ou bairro → em cada card vê cidade, endereço, telefone e quantas campanhas ativas ela tem → "Ver no mapa" abre o Google Maps com o endereço; o nome leva ao perfil público (UC04).
- **Alternativos:** nenhuma instituição encontrada → mensagem para tentar outra busca. Instituição sem endereço completo → o card não mostra o endereço nem o "Ver no mapa".

### UC14 — Acompanhar o impacto (RF27)
- **Ator:** Doador, Receptor (impacto pessoal) · Visitante (impacto da plataforma)
- **Fluxo principal (pessoal):** abre a página Doações → o painel "Seu impacto" mostra os itens doados, as doações concluídas, as campanhas ajudadas e os itens por categoria; quem tem campanhas vê também os itens recebidos nelas.
- **Fluxo principal (plataforma):** na Home, a faixa mostra os itens doados, as doações concluídas, as instituições e as campanhas ativas de todo o Donatin.
- **Regra:** só contam as doações **concluídas** (confirmadas pelo receptor), como na métrica "impacto estimado" do RFC. Sem nenhuma concluída, o painel explica quando o impacto vai aparecer.

### UC15 — Anunciar um item (RF05, RF06, RF09, RN03, RN13)
- **Ator:** Doador
- **Fluxo principal:** em "Anúncios" clica em "Novo anúncio" → informa título, descrição, categoria, qual é o item, a quantidade disponível e a imagem (opcional) → escolhe como o item chega a quem pedir: **Coleta** (a pessoa busca no endereço informado, que fica público no anúncio), **Entrega** (o dono leva) ou as duas → publica. Nos pedidos recebidos, pode pedir outra data (UC08), marcar o item como entregue e cancelar; pode editar ou encerrar o anúncio enquanto ele está ativo.
- **Alternativos:** dados inválidos → mensagens nos campos. Na edição, a quantidade não pode ficar menor do que o que já foi entregue.

### UC16 — Buscar e pedir um item (RF07, RF08, RF16, RF20, RN14)
- **Ator:** Visitante (busca), Receptor (pede)
- **Fluxo principal:** abre "Anúncios" → busca por palavra ou categoria (só aparecem anúncios ativos e com item disponível, 30 por página) → no detalhe clica em "Pedir este item" → informa a quantidade, a forma (se o anúncio aceita as duas), o endereço (só na entrega) e uma data → o pedido fica **Pendente** e o dono é notificado. Na entrega, o dono clica em "Marcar como entregue"; depois disso, quem pediu clica em "Item recebido": o pedido fica **Concluído** e a quantidade sai do disponível. Antes da marcação do dono, quem pediu vê só "Aguardando o dono do anúncio marcar o item como entregue".
- **Alternativos:** o próprio dono, anúncio encerrado ou esgotado → o botão fica desativado com o motivo. Quantidade maior que a disponível → erro no campo. O dono pediu outra data → quem pediu reagenda (UC09).
