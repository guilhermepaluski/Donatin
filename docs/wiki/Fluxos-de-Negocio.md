# Fluxos de Negócio

Os fluxos completos do sistema, **da tela até o banco**, com os arquivos envolvidos em cada passo.

Ciclo de vida de uma doação:

```mermaid
stateDiagram-v2
    [*] --> Pendente: doador doa (POST /donations)
    Pendente --> Concluida: receptor confirma (POST /donations/{id}/confirm)
    Pendente --> Cancelada: doador ou receptor cancela (POST /donations/{id}/cancel)
    Pendente --> Pendente: doador edita (PUT /donations/{id})
    Concluida --> [*]
    Cancelada --> [*]
    note right of Pendente
        Só daqui a doação muda de estado (RN07).
        Concluída e Cancelada são finais.
    end note
```

Ciclo de vida do agendamento (um por doação, RN05):

```mermaid
stateDiagram-v2
    [*] --> Confirmado: criado junto com a doação
    Confirmado --> Recusado: receptor recusa antes da data (RN08)
    Recusado --> Confirmado: doador propõe nova data (Reschedule)
    Confirmado --> Recusado: doação cancelada (RefuseWithDonation)
```

---

## Fluxo 1 — Cadastro, login e sessão (JWT)

```mermaid
sequenceDiagram
    actor U as Usuário
    participant F as Front (LoginPage + AuthContext)
    participant A as AuthController
    participant H as PasswordHasher (BCrypt)
    participant T as TokenService
    participant DB as PostgreSQL

    U->>F: e-mail + senha
    F->>A: POST /api/auth/login
    A->>DB: busca usuário pelo e-mail (normalizado em minúsculas)
    A->>H: VerifyPassword(senha, hash do banco)
    alt senha errada ou e-mail inexistente
        A-->>F: 401 "Credenciais inválidas."
    else ok
        A->>T: GenerateToken(user)
        T-->>A: JWT assinado (HMAC-SHA256, expira em 8h)
        A-->>F: { token, id, name, email }
        F->>F: salva o token no localStorage
        F->>A: GET /api/users/me (Authorization: Bearer token)
        A-->>F: perfil completo → usuário logado
    end
```

**Passo a passo no código:**

1. **Tela** — [`LoginPage.tsx`](../blob/main/web/src/pages/LoginPage.tsx) valida o formulário com Zod e chama `login()` do contexto.
2. **Sessão** — [`AuthContext.tsx`](../blob/main/web/src/auth/AuthContext.tsx): `login()` chama a API, e `startSession()` guarda o token (`tokenStorage.set`) e carrega o perfil por `GET /users/me`.
3. **Chamada HTTP** — [`lib/api.ts`](../blob/main/web/src/lib/api.ts): a função `api()` coloca `Authorization: Bearer <token>` em **toda** requisição e transforma erros da API em `ApiError` (com a mensagem e os erros de cada campo).
4. **API** — [`AuthController.cs`](../blob/main/api/Donatin.Api/Controllers/AuthController.cs): `Register` verifica e-mail/CNPJ repetido (409), criptografa a senha com BCrypt e salva; `Login` confere o hash.
5. **Token** — [`TokenService.cs`](../blob/main/api/Donatin.Infrastructure/Services/TokenService.cs): coloca o **id do usuário** na claim `NameIdentifier`.
6. **Validação do token** — [`Program.cs`](../blob/main/api/Donatin.Api/Program.cs): `AddJwtBearer` confere assinatura, emissor, público e validade. Nos controllers, `TryGetUserId` lê o id da claim; é assim que a API sabe **quem** está fazendo cada requisição.
7. **Ao reabrir o site** — o `AuthContext` vê que há token salvo e chama `/users/me`; se o token expirou, ele é apagado e o usuário volta a ser visitante.

> **Segurança:** a senha nunca é guardada, só o hash BCrypt. A mensagem de erro do login é a mesma para e-mail e senha errados, para não revelar quais e-mails existem.

### Recuperar a senha (RF03)

```mermaid
sequenceDiagram
    actor U as Usuário
    participant F as Front
    participant A as AuthController
    participant E as SmtpEmailSender (Gmail)
    participant DB as PostgreSQL

    U->>F: "Esqueci minha senha" + e-mail (ForgotPasswordPage)
    F->>A: POST /api/auth/forgot-password
    A->>DB: busca o usuário pelo e-mail
    opt a conta existe
        A->>A: gera um código aleatório (RandomNumberGenerator)
        A->>DB: User.StartPasswordReset(hash BCrypt do código) — vale 30 min
        A->>E: e-mail com o link /reset-password?email=...&token=código
    end
    A-->>F: 200 "Se esse e-mail estiver cadastrado, enviamos um link..."
    U->>F: abre o link e digita a nova senha (ResetPasswordPage)
    F->>A: POST /api/auth/reset-password { email, token, newPassword }
    A->>A: link ainda vale? código confere com o hash? (senão 400)
    A->>DB: User.ResetPassword(hash da nova senha) — apaga o código
    A-->>F: 200 → "Entre com a nova senha"
```

- **Mesma resposta exista ou não a conta:** o `forgot-password` responde sempre a mesma mensagem, para ninguém descobrir quais e-mails estão cadastrados.
- **No banco vai só o hash do código**, com o mesmo `IPasswordHasher` (BCrypt) das senhas: quem tiver acesso ao banco não consegue montar um link válido.
- **Vale 30 minutos e uma vez só:** `User.HasValidPasswordReset` confere o prazo; `ResetPassword` troca a senha e apaga o código. Pedir de novo substitui o código anterior.
- **E-mail:** [`SmtpEmailSender.cs`](../blob/main/api/Donatin.Infrastructure/Services/SmtpEmailSender.cs) usa o SMTP do Gmail (`System.Net.Mail`, sem pacote extra), atrás da interface `IEmailSender` (nos testes, o Moq faz o papel do Gmail). Sem `Email__User`/`Email__Password` a API sobe normalmente: só o envio falha (503).
- **Endereço do link:** é a URL do front já configurada no CORS (`Cors__AllowedOrigins__0`).
- **No front:** a nova senha usa as mesmas regras do cadastro (`lib/passwordRules.ts`), e as telas reaproveitam o painel do login (`AuthPanel`).

---

## Fluxo 2 — Criar e encontrar uma campanha

```mermaid
sequenceDiagram
    actor R as Receptor
    participant F as CreateCampaignPage
    participant C as CampaignsController
    participant E as Campaign (entidade)
    participant Repo as CampaignRepository

    R->>F: título, descrição, categoria, meta, prazo, forma de receber
    F->>C: POST /api/campaigns (JWT)
    C->>C: TryGetUserId → dono da campanha
    C->>E: new Campaign(...)
    E->>E: valida título, meta > 0, prazo futuro, endereço de entrega
    alt regra violada
        E-->>C: ArgumentException
        C-->>F: 400 { message }
    else ok
        C->>Repo: AddAsync(campaign)
        C-->>F: 201 Created
    end
```

- **Regras** — no construtor de [`Campaign.cs`](../blob/main/api/Donatin.Domain/Entities/Campaign.cs): meta maior que zero, prazo no futuro, e endereço de entrega obrigatório **só** quando a campanha recebe por Entrega (se não, o endereço nem é guardado — LGPD).
- **Busca** — `GET /campaigns?category=&keyword=&page=` → `CampaignRepository.SearchActivePageAsync` traz só campanhas **ativas, no prazo e sem a meta atingida** (RN14), uma página por vez. Se o dono aumentar a meta, a campanha volta para a lista. A Home usa `GET /campaigns/closest-to-goal?limit=3`.
- **Encerrar** — `DELETE /campaigns/{id}` não apaga: chama `campaign.CloseCampaign()` (`IsActive = false`), o chamado **soft delete**, para manter o histórico das doações. Só o dono pode (403).
- **Paginação** — `GET /campaigns` e `GET /advertisements` devolvem `{ items, page, pageSize, totalCount, totalPages }` ([`PagedResponseDTO`](../blob/main/api/Donatin.Api/DTOs/PagedResponseDTO.cs)): 30 itens por página, no máximo 50. Valores fora do limite são ajustados no controller (`Math.Clamp`), e a ordem é da mais recente para a mais antiga, com desempate pelo `Id`, para evitar itens repetidos entre as páginas. No front, a página fica na URL (`useSearchFilters`) e os números são clicáveis (`Pagination`).
- **Editar e encerrar na tela** — na `CampaignDetailsPage`, o dono de uma campanha ativa vê os botões "Editar campanha" e "Encerrar campanha" (este pede confirmação, porque a campanha não pode ser reaberta). Editar abre a `EditCampaignPage` (`/campaigns/:id/edit`), que reaproveita o formulário da `CreateCampaignPage` já preenchido e salva com `PUT /campaigns/{id}`, regras em `Campaign.UpdateCampaign()`.
- **Instituições (RF13)** — `GET /institutions?keyword=` (público) → `UserRepository.GetInstitutionsAsync` traz quem tem CNPJ, filtrando por nome, cidade ou bairro. O `InstitutionsController` conta as campanhas ativas de cada uma (reaproveita o `SearchActiveAsync`) e ordena: primeiro quem tem campanhas ativas, depois por nome. Cada item é o mesmo `PublicUserDTO` do perfil público (só instituições mostram telefone e endereço) + `ActiveCampaigns`. No front, a `InstitutionsPage` (`/institutions`) mostra os cards; "Ver no mapa" é só um link para `google.com/maps/search/?api=1&query=<endereço>` (`lib/maps.ts`), sem chave de API nem coordenadas no banco.
- **Calculados** — `IsGoalReached` (arrecadado ≥ meta) e `HasExpired` (prazo passou) são propriedades calculadas, não colunas do banco.

---

## Fluxo 3 — Doar e agendar a entrega

```mermaid
sequenceDiagram
    actor D as Doador
    participant F as DonatePage
    participant C as DonationsController
    participant Camp as Campaign
    participant Don as Donation / Schedule
    participant Repo as DonationRepository
    participant N as NotificationRepository

    D->>F: quantidade, Coleta/Entrega, endereço (se coleta), data
    F->>C: POST /api/donations (JWT)
    C->>Camp: busca a campanha
    C->>C: ativa? no prazo? meta atingida? é a própria campanha?
    C->>C: define o método (Entrega, Coleta ou o escolhido)
    C->>Don: new Donation(...) → status Pendente
    C->>Don: new Schedule(donation.Id, data) → status Confirmado
    C->>N: notifica o dono da campanha (DoacaoRecebida)
    C->>Repo: AddWithScheduleAsync(donation, schedule) → um único SaveChanges
    C-->>F: 201 Created → vai para "Doações"
```

**Onde ficam as regras:**

| Regra | Onde |
|---|---|
| Campanha encerrada, expirada ou com meta atingida não recebe doação | `DonationsController.Create` (o front também bloqueia, em [`donationRules.ts`](../blob/main/web/src/lib/donationRules.ts)) |
| Não pode doar para a própria campanha | `DonationsController.Create` |
| Anônimo só na Entrega | `DonationsController.Create` (o front desmarca "anônimo" ao escolher Coleta) |
| Quantidade > 0 e endereço completo na Coleta | construtor de [`Donation.cs`](../blob/main/api/Donatin.Domain/Entities/Donation.cs) |
| Data do agendamento no futuro (RN04) | construtor de [`Schedule.cs`](../blob/main/api/Donatin.Domain/Entities/Schedule.cs) |

**Por que `AddWithScheduleAsync`?** Doação e agendamento são gravados no **mesmo** `SaveChangesAsync`: ou os dois entram no banco, ou nenhum entra (transação). A notificação também: `NotificationRepository.AddAsync` só **adiciona ao contexto** do EF (não salva), então ela é gravada junto, no mesmo `SaveChangesAsync`.

---

## Fluxo 4 — Recusar a data e reagendar

1. **Receptor recusa** — `POST /schedules/{id}/refuse` em [`SchedulesController.cs`](../blob/main/api/Donatin.Api/Controllers/SchedulesController.cs):
   - só o dono da campanha (403) e só com a doação Pendente (400);
   - `schedule.RefuseSchedule(motivo)`: só se estiver Confirmado **e antes da data prevista** (RN08) — senão `InvalidOperationException` → 400;
   - notifica o doador (`ReagendamentoSolicitado`), com o motivo.
2. **Doador propõe nova data** — `POST /schedules`:
   - só quem fez a doação (403);
   - como já existe um agendamento, chama `existing.Reschedule(novaData)`: volta para Confirmado e limpa o motivo. **Não** cria um segundo registro (RN05, garantido também pelo índice único no banco);
   - notifica o receptor (`Reagendado`).
3. **Pedido de item anunciado** — os mesmos dois endpoints servem para os pedidos (Fluxo 7): o `POST /schedules` recebe `itemRequestId` no lugar de `donationId` e só quem pediu pode propor a data; no `POST /schedules/{id}/refuse`, se o agendamento é de um pedido, só o dono do anúncio pode recusar. As regras são as mesmas, porque ficam em `Schedule`.

---

## Fluxo 5 — Confirmar o recebimento (ou cancelar)

```mermaid
sequenceDiagram
    actor R as Receptor
    participant F as MyCampaignsAndDonationsPage
    participant C as DonationsController
    participant Don as Donation
    participant Camp as Campaign

    R->>F: "Confirmar recebimento"
    F->>C: POST /api/donations/{id}/confirm
    C->>C: é o dono da campanha? (senão 403)
    C->>Don: ConfirmDonation() → EnsurePending → Concluida
    C->>Camp: AddDonation(quantidade) → CurrentAmount += quantidade
    C->>C: notifica o doador (DoacaoConcluida)
    C->>C: SaveChangesAsync() (doação + campanha juntas)
    C-->>F: 200 → a barra de progresso da campanha sobe
```

- **RN07** — `Donation.EnsurePending()` impede mexer numa doação que não está Pendente (confirmar duas vezes, cancelar uma concluída…).
- **Campanha já encerrada?** O recebimento ainda pode ser confirmado: a doação foi feita dentro do prazo. Quem bloqueia **novas** doações é o `POST /donations`.
- **Cancelar** — `POST /donations/{id}/cancel`: doador **ou** receptor, só se Pendente. Também recusa o agendamento (`RefuseWithDonation`) e notifica **a outra parte** ("O doador cancelou…" / "O dono da campanha cancelou…").
- **Editar (RF09)** — `PUT /donations/{id}`: só o **doador**, só se Pendente e com a campanha ativa e no prazo. A regra fica em `Donation.UpdateDonation()` (chama `EnsurePending`, valida a quantidade, o endereço da coleta e proíbe coleta anônima); o controller só confere quem é o doador e qual método a campanha permite (`ResolveMethod`, o mesmo do `POST`). A data não muda aqui, e sim pelo reagendamento. No front, a `EditDonationPage` reaproveita o formulário da `DonatePage`, já preenchido e sem o campo de data. O receptor é notificado (`DoacaoEditada`).

---

## Fluxo 6 — Enviar a imagem da capa (RF06, RNF19)

```mermaid
sequenceDiagram
    actor R as Receptor
    participant F as ImagePicker (campanha ou anúncio)
    participant C as UploadsController
    participant S as BlobImageStorage
    participant B as Azure Blob Storage

    R->>F: clica na moldura e escolhe a imagem
    F->>C: POST /api/uploads/image (FormData, campo "file")
    C->>C: arquivo existe? JPG/PNG/WEBP? até 5 MB?
    alt inválido
        C-->>F: 400 { message } → aparece embaixo da moldura
    else ok
        C->>C: nome aleatório: GUID + extensão
        C->>S: UploadAsync(arquivo, nome, tipo)
        S->>B: salva no contêiner "images"
        S-->>C: URL pública
        C-->>F: 200 { url } → prévia aparece
    end
    R->>F: Publicar campanha
    F->>F: POST /api/campaigns com imageUrl = URL
```

- **Onde fica cada coisa:** a validação em [`UploadsController.cs`](../blob/main/api/Donatin.Api/Controllers/UploadsController.cs); a conversa com a Azure em [`BlobImageStorage.cs`](../blob/main/api/Donatin.Infrastructure/Services/BlobImageStorage.cs), atrás da interface `IImageStorage` (nos testes, o Moq faz o papel do Storage); no front, o componente [`ImagePicker.tsx`](../blob/main/web/src/components/ImagePicker.tsx) (usado na criação de campanha e de anúncio).
- **Segurança:** só usuário logado envia; **SVG e HTML são recusados** (podem conter script); o arquivo nunca usa o nome enviado pelo usuário; o tipo gravado no Blob é definido pela API; `RequestSizeLimit` corta requisições gigantes antes de ler tudo.
- **No front:** a moldura é um `<label htmlFor="image">` — clicar nela abre o `<input type="file">`, que fica escondido visualmente (`sr-only`) mas acessível por teclado. A imagem fica numa moldura de tamanho fixo (`absolute` + `object-cover`), então nunca estica a tela.
- **A função `api()`** manda `FormData` como está (sem `JSON.stringify` nem `Content-Type`), porque o navegador monta o envio do arquivo.

---

## Fluxo 7 — Anunciar um item e pedir (anúncios)

Caminho inverso da campanha: quem **tem** o item publica o anúncio e quem **precisa** pede. Entidades [`Advertisement.cs`](../blob/main/api/Donatin.Domain/Entities/Advertisement.cs) e [`ItemRequest.cs`](../blob/main/api/Donatin.Domain/Entities/ItemRequest.cs).

```mermaid
stateDiagram-v2
    [*] --> Pendente: alguém pede o item (POST /item-requests)
    Pendente --> Pendente: o dono marca como entregue (POST /item-requests/{id}/deliver)
    Pendente --> Concluida: quem pediu confirma o recebimento, só depois da entrega marcada (POST /item-requests/{id}/confirm)
    Pendente --> Cancelada: quem pediu ou o dono cancela (POST /item-requests/{id}/cancel)
    Concluida --> [*]
    Cancelada --> [*]
```

1. **Anunciar** — `CreateAdvertisementPage` → `POST /advertisements` ([`AdvertisementsController.cs`](../blob/main/api/Donatin.Api/Controllers/AdvertisementsController.cs)). O `ReceiveOption` tem o mesmo sentido da campanha, do ponto de vista de quem doa: **Entrega** = o dono leva o item; **Coleta** = quem pediu busca. Por isso o endereço de retirada só é exigido (e guardado, LGPD) quando há coleta.
2. **Buscar** — `AdvertisementsPage` → `GET /advertisements?category=&keyword=&page=`: `SearchAvailablePageAsync` só traz anúncios **ativos** e com **item disponível** (RN14). A busca e os filtros são o mesmo componente da lista de campanhas (`SearchFilters`).
3. **Pedir** — `RequestItemPage` → `POST /item-requests` ([`ItemRequestsController.cs`](../blob/main/api/Donatin.Api/Controllers/ItemRequestsController.cs)): cria o pedido e o agendamento juntos (`AddWithScheduleAsync`, como na doação) e notifica o dono (`DoacaoRecebida`).
4. **Combinar a data** — igual às doações (Fluxo 4): o dono pode pedir outra data e quem pediu reagenda.
5. **Confirmar (duas etapas)** — assim ninguém conclui sozinho um pedido que não recebeu:
   - **o dono marca como entregue** — `POST /item-requests/{id}/deliver` → `MarkAsDelivered()` guarda o `DeliveredAt` e avisa quem pediu (`Lembrete`). Só o dono pode, e só no pedido de quem realmente recebeu;
   - **quem pediu confirma o recebimento** — `POST /item-requests/{id}/confirm`: quem pediu é o **receptor**, então a confirmação final é dele (RF20/RN06). `ConfirmRequest()` só passa se a entrega já foi marcada; aí `advertisement.AddDelivered(quantidade)` diminui o disponível. Quando tudo é entregue, `IsSoldOut` fica verdadeiro e o anúncio sai da busca.
   - **Duas confirmações ao mesmo tempo:** `DeliveredAmount` é um *concurrency token* no `AppDbContext`. O `UPDATE` só acontece se o valor no banco ainda for o que foi lido; senão o EF lança `DbUpdateConcurrencyException` e a API responde **409** ("Tente de novo"), em vez de passar do estoque. O pedido, o anúncio e a notificação são salvos num único `SaveChangesAsync` (uma transação).

| Regra | Onde |
|---|---|
| Não pode pedir o próprio item, nem de anúncio encerrado ou esgotado | `ItemRequestsController.Create` (o front também bloqueia, em [`advertisementsEnums.ts`](../blob/main/web/src/lib/advertisementsEnums.ts)) |
| Quantidade pedida até o disponível | `ItemRequestsController.Create` e o schema do `RequestItemPage` |
| Pedido nunca é anônimo | `ItemRequest` não tem esse campo |
| Endereço de quem pediu só na Entrega | construtor de `ItemRequest` |
| Só o dono marca como entregue | `ItemRequestsController.MarkAsDelivered` |
| Só quem pediu confirma, e só depois da entrega marcada; ao confirmar, ainda precisa haver itens | `ItemRequest.ConfirmRequest` e `ItemRequestsController.ConfirmReceipt` |
| Duas confirmações simultâneas não passam do estoque (409) | `DeliveredAmount` com `IsConcurrencyToken()` no `AppDbContext` |
| A quantidade do anúncio não fica menor que o já entregue | `Advertisement.UpdateAdvertisement` |
| Método escolhido conforme o anúncio | `ReceiveOption.ResolveMethod` (o mesmo das doações) |

No front, `MyAdvertisementsPage` ("Anúncios e pedidos") tem as abas **Meus pedidos** e **Pedidos recebidos**; o `ItemRequestCard` mostra o endereço e o telefone do outro lado e reaproveita o `ScheduleCard` das doações.

---

## Impacto (RF27)

- **A regra:** só contam as doações **concluídas** (confirmadas pelo receptor), como na métrica "impacto estimado" do RFC. Nada é guardado no banco: o [`ImpactController.cs`](../blob/main/api/Donatin.Api/Controllers/ImpactController.cs) calcula os números na hora, com LINQ, sem migration.
- **O que entra na conta:** as doações feitas em **campanhas**. Os pedidos de anúncios não entram no impacto.
- **`GET /impact/mine`** (logado) → pega as doações do usuário (`GetDonationByUserIdAsync`), fica só com as concluídas e devolve: itens doados (soma das quantidades), doações concluídas, campanhas diferentes ajudadas e itens por categoria. Os **itens recebidos** são a soma do `CurrentAmount` das campanhas do usuário (esse valor só sobe quando o dono confirma o recebimento).
- **`GET /impact`** (público) → soma todas as doações concluídas (`GetDonationByStatusAsync`) e conta as instituições e as campanhas ativas. São as métricas da seção de sucesso do RFC.
- **Por que sem DTO:** a resposta é só leitura e não espelha nenhuma entidade, então o controller devolve um objeto anônimo (`Ok(new { ... })`), como já faz com as mensagens de erro.
- **No front:** `ImpactSummary` no topo da página Doações e `PlatformImpact` na Home. Se a chamada falhar, eles simplesmente não aparecem, para não quebrar a página.

---

## Notificações (RN15)

Todo controller que muda o estado de uma doação chama um `Notify(destinatário, remetente, ...)`. Se o destinatário é a própria pessoa que fez a ação, nada é enviado. No front, o [`NotificationBell.tsx`](../blob/main/web/src/components/NotificationBell.tsx) busca `GET /notifications/unread-count` para o número no sininho, lista `GET /notifications/mine` e marca como lida com `POST /notifications/{id}/read` (ou `read-all`). Ao clicar, as notificações de doação abrem `/my-donations` e as de anúncio abrem `/my-advertisements`; os tipos que sempre vão para o dono (`DoacaoRecebida`, `Reagendado` e `DoacaoConcluida`) já abrem a aba "Pedidos recebidos".

| Evento | Quem recebe | Tipo |
|---|---|---|
| Nova doação | Receptor | `DoacaoRecebida` |
| Receptor recusou a data | Doador | `ReagendamentoSolicitado` |
| Doador escolheu nova data | Receptor | `Reagendado` |
| Recebimento confirmado | Doador | `DoacaoConcluida` |
| Doação cancelada | A outra parte | `DoacaoCancelada` |
| Doador editou a doação | Receptor | `DoacaoEditada` |

Os pedidos de itens anunciados usam os mesmos tipos (`DoacaoRecebida` para um novo pedido, `Lembrete` quando o dono marca como entregue, `DoacaoConcluida`, `DoacaoCancelada`, `Reagendado` e `ReagendamentoSolicitado`), com o texto falando do anúncio. A notificação aponta para o pedido (`ItemRequestId`) em vez da doação.

---

## Tabela de endpoints

| Método | Rota | Auth | O que faz |
|---|---|---|---|
| POST | `/api/auth/register` | — | Cria conta e devolve o JWT |
| POST | `/api/auth/login` | — | Autentica e devolve o JWT |
| POST | `/api/auth/forgot-password` | — | Envia o link de redefinição de senha por e-mail (RF03) |
| POST | `/api/auth/reset-password` | — | Troca a senha com o código do link (RF03) |
| GET | `/api/users/me` | ✔ | Meu perfil |
| PUT | `/api/users/me` | ✔ | Edita meu perfil |
| GET | `/api/users/{id}/public` | — | Perfil público |
| GET | `/api/institutions` | — | Instituições com campanhas ativas (`?keyword=` nome, cidade ou bairro) |
| GET | `/api/campaigns` | — | Campanhas ativas, no prazo e sem a meta atingida (`?category=&keyword=&page=&pageSize=`), paginadas |
| GET | `/api/campaigns/closest-to-goal` | — | Mais perto da meta (Home) |
| GET | `/api/campaigns/{id}` | — | Detalhe |
| GET | `/api/campaigns/user/{userId}` | — | Campanhas de um usuário |
| POST | `/api/campaigns` | ✔ | Cria campanha |
| PUT | `/api/campaigns/{id}` | ✔ dono | Atualiza campanha |
| DELETE | `/api/campaigns/{id}` | ✔ dono | Encerra (soft delete) |
| POST | `/api/donations` | ✔ | Doa + agenda |
| GET | `/api/donations/mine` | ✔ | Minhas doações |
| GET | `/api/donations/campaign/{id}` | ✔ dono | Doações recebidas por uma campanha |
| GET | `/api/donations/{id}` | ✔ doador ou dono | Detalhe |
| POST | `/api/donations/{id}/confirm` | ✔ dono | Confirma recebimento |
| PUT | `/api/donations/{id}` | ✔ doador | Edita a doação pendente |
| POST | `/api/donations/{id}/cancel` | ✔ doador ou dono | Cancela |
| GET | `/api/schedules/mine` | ✔ | Meus agendamentos (como doador ou dono) |
| GET | `/api/schedules/donation/{id}` | ✔ | Agendamento de uma doação |
| POST | `/api/schedules` | ✔ doador ou quem pediu | Propõe (nova) data (`donationId` ou `itemRequestId`) |
| POST | `/api/schedules/{id}/refuse` | ✔ dono | Recusa a data (da doação ou do pedido) |
| GET | `/api/advertisements` | — | Anúncios ativos e com item disponível (`?category=&keyword=&page=&pageSize=`), paginados |
| GET | `/api/advertisements/{id}` | — | Detalhe do anúncio |
| GET | `/api/advertisements/user/{userId}` | — | Anúncios de um usuário |
| POST | `/api/advertisements` | ✔ | Cria anúncio |
| PUT | `/api/advertisements/{id}` | ✔ dono | Atualiza anúncio |
| DELETE | `/api/advertisements/{id}` | ✔ dono | Encerra (soft delete) |
| POST | `/api/item-requests` | ✔ | Pede um item + agenda |
| GET | `/api/item-requests/mine` | ✔ | Meus pedidos |
| GET | `/api/item-requests/advertisement/{id}` | ✔ dono | Pedidos recebidos por um anúncio |
| GET | `/api/item-requests/{id}` | ✔ quem pediu ou dono | Detalhe do pedido |
| POST | `/api/item-requests/{id}/deliver` | ✔ dono | Marca o item como entregue (1ª confirmação) |
| POST | `/api/item-requests/{id}/confirm` | ✔ quem pediu | Confirma o recebimento (2ª confirmação) |
| POST | `/api/item-requests/{id}/cancel` | ✔ quem pediu ou dono | Cancela |
| POST | `/api/uploads/image` | ✔ | Envia uma imagem (JPG/PNG/WEBP, até 5 MB) e devolve a URL |
| GET | `/api/impact/mine` | ✔ | Meu impacto: o que doei e o que minhas campanhas receberam |
| GET | `/api/impact` | — | Impacto da plataforma (Home) |
| GET | `/api/notifications/mine` | ✔ | Minhas notificações |
| GET | `/api/notifications/unread-count` | ✔ | Quantidade não lida |
| POST | `/api/notifications/{id}/read` | ✔ | Marca uma como lida |
| POST | `/api/notifications/read-all` | ✔ | Marca todas como lidas |

**Códigos de resposta usados:** 200 OK · 201 Created · 204 No Content · 400 regra de negócio violada · 401 sem login · 403 logado mas sem permissão · 404 não encontrado · 409 conflito (e-mail/CNPJ repetido ou duas confirmações simultâneas do mesmo anúncio) · 503 falha no envio do e-mail de redefinição de senha.
