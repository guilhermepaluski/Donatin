# Requisitos

Requisitos do [RFC](../blob/main/docs/RFC-Donatin-Guilherme_Mafra_Paluski.md) e a situação de cada um na versão atual.

**Legenda:** ✅ implementado · 🟡 parcial · ⏳ trabalho futuro · ➖ fora do escopo atual (decisão consciente)

> O RFC mistura dois modelos, e os dois foram implementados (ver [Decisões Técnicas](Decisoes-Tecnicas)): a **campanha**, em que quem precisa pede e o doador contribui (`Campaign` + `Donation`), e o **anúncio**, em que quem tem um item oferece e quem precisa pede (`Advertisement` + `ItemRequest`). Os RFs de "doação" abaixo valem para os dois.

## Requisitos Funcionais

| RF | Descrição | Situação | Onde está |
|---|---|---|---|
| RF01 | Criar conta (CPF ou CNPJ) | ✅ | `POST /auth/register` · `RegisterPage` |
| RF02 | Login com e-mail e senha | ✅ | `POST /auth/login` · `LoginPage` |
| RF03 | Recuperar senha | ✅ | link por e-mail (Gmail/SMTP), válido por 30 min e de uso único: `POST /auth/forgot-password` e `POST /auth/reset-password` · `ForgotPasswordPage`, `ResetPasswordPage` |
| RF04 | Editar perfil | ✅ | `PUT /users/me` · `ProfilePage` |
| RF05 | Cadastrar doação | ✅ | doar para campanha: `POST /donations` · `DonatePage`; anunciar um item: `POST /advertisements` · `CreateAdvertisementPage` |
| RF06 | Informar descrição, categoria, quantidade e imagens | ✅ | no anúncio e na campanha; imagem da capa enviada por upload (`POST /uploads/image`, componente `ImagePicker`) |
| RF07 | Visualizar campanhas disponíveis | ✅ | `GET /campaigns` · `CampaignsPage`, `HomePage`; itens doados: `GET /advertisements` · `AdvertisementsPage` |
| RF08 | Pesquisar por categoria ou palavra-chave | ✅ | `GET /campaigns?category=&keyword=&page=` e `GET /advertisements?category=&keyword=&page=`, com 30 itens por página; categorias: Animais, Educação, Roupas, Higiene, Lazer e Outros |
| RF09 | Editar ou remover a própria doação | ✅ | doação pendente: editar com `PUT /donations/{id}` · `EditDonationPage`, cancelar com `POST /donations/{id}/cancel`; anúncio: editar com `PUT /advertisements/{id}` · `EditAdvertisementPage`, encerrar com `DELETE /advertisements/{id}` |
| RF10 | Solicitar doação por meio de campanhas | ✅ | `POST /campaigns` · `CreateCampaignPage` |
| RF11 | Instituições publicam necessidades | ✅ | campanhas (qualquer usuário pode publicar) |
| RF12 | Cadastro de instituições | ✅ | cadastro com CNPJ (`User.IsInstitution`) |
| RF13 | Visualizar informações de instituições | ✅ | lista com busca e localização: `GET /institutions?keyword=` · `InstitutionsPage` ("Ver no mapa" abre o Google Maps); detalhe no perfil público `GET /users/{id}/public` |
| RF14 | Consultar necessidades de cada instituição | ✅ | campanhas do usuário no perfil público (`GET /campaigns/user/{id}`) |
| RF15 | Instituição atualiza dados e necessidades | ✅ | dados: perfil. Campanha: `PUT`/`DELETE /campaigns/{id}` · `EditCampaignPage` e botões Editar/Encerrar na `CampaignDetailsPage` |
| RF16 | Agendar entrega | ✅ | data escolhida na doação ou no pedido do item; `POST /schedules` para nova data |
| RF17 | Definir data e horário | ✅ | `Schedule.ScheduleDate` (só datas futuras) |
| RF18 | Visualizar agendamentos | ✅ | `GET /schedules/mine` · `MyCampaignsAndDonationsPage` |
| RF19 | Cancelar agendamento | ✅ | receptor recusa a data (`POST /schedules/{id}/refuse`); cancelar a doação recusa o agendamento |
| RF20 | Receptor confirma o recebimento | ✅ | campanha: o dono confirma (`POST /donations/{id}/confirm`); anúncio: o dono marca como entregue (`POST /item-requests/{id}/deliver`) e depois quem pediu confirma (`POST /item-requests/{id}/confirm`) |
| RF21 | Notificações sobre agendamentos | ✅ | sininho (`NotificationBell`) · `/notifications` |
| RF22 | Lembretes relacionados às doações | ⏳ | tipo `Lembrete` existe, envio automático é futuro |
| RF23 | Contato por link de telefone | ✅ | links `tel:` no perfil e no card da doação |
| RF24 | Histórico de doações | ✅ | `GET /donations/mine`; pedidos de itens: `GET /item-requests/mine` · `MyAdvertisementsPage` |
| RF25 | Instituição acompanha solicitações recebidas | ✅ | `GET /donations/campaign/{id}`; pedidos dos meus anúncios: `GET /item-requests/advertisement/{id}` |
| RF26 | Status das doações | ✅ | Pendente · Concluída · Cancelada (badge no card) |
| RF27 | Impacto estimado das doações | ✅ | painel "Seu impacto" na página Doações (`GET /impact/mine`) e números da plataforma na Home (`GET /impact`); só contam doações concluídas, como na métrica do RFC |

## Regras de Negócio

| RN | Regra | Situação | Onde é garantida |
|---|---|---|---|
| RN01 | Só usuários autenticados cadastram/alteram doações | ✅ | `[Authorize]` no `DonationsController` |
| RN02 | Só instituições publicam campanhas | ➖ | decisão: qualquer usuário pode criar campanha |
| RN03 | Informações mínimas obrigatórias | ✅ | validações nos DTOs e nos construtores de `Campaign` e `Advertisement` |
| RN04 | Sem agendamentos no passado | ✅ | `Schedule` (`OnlyFutureSchedules`) |
| RN05 | Um agendamento ativo por doação | ✅ | índice único em `Schedules.DonationId`; nova data **reagenda** o mesmo registro |
| RN06 | Expiração após 7 dias sem confirmação | ➖ | decisão: após conversa com o professor, a expiração automática não foi considerada necessária. Quem doou ou recebe pode cancelar uma doação (ou um pedido) pendente a qualquer momento. O status `Expirada` existe no modelo, mas não é usado |
| RN07 | Doação concluída não pode ser alterada | ✅ | `Donation.EnsurePending` |
| RN08 | Recusar agendamento só antes da data prevista | ✅ | `Schedule.RefuseSchedule` |
| RN09 | Histórico das ações principais | 🟡 | datas de criação + notificações de cada mudança |
| RN10 | E-mail não pode repetir | ✅ | `AuthController.Register` (409) + índice único |
| RN11 | Campanha com descrição clara | ✅ | descrição obrigatória |
| RN12 | Denunciar campanhas | ⏳ | exige moderação (papel de administrador) |
| RN13 | Só o dono edita/remove a própria campanha | ✅ | `CampaignsController` e `AdvertisementsController` (403) |
| RN14 | Pesquisa mostra só campanhas ativas | ✅ | campanhas ativas, no prazo e sem a meta atingida: `CampaignRepository.SearchActivePageAsync`; anúncios ativos e com item disponível: `AdvertisementRepository.SearchAvailablePageAsync` |
| RN15 | Notificar mudanças em agendamentos e doações | ✅ | `Notify(...)` nos controllers |

Regras adicionais que surgiram na implementação:

- Ninguém pode doar para a **própria campanha**.
- Campanha **encerrada, expirada ou com a meta atingida** não aceita novas doações (o front mostra o motivo; o back devolve 400).
- Doação **anônima** só é permitida na modalidade **Entrega** (na coleta o receptor precisa saber quem buscar).
- O recebimento pode ser confirmado mesmo se a campanha já encerrou/expirou: a doação foi feita dentro do prazo.
- **Anúncio:** ninguém pede o **próprio item**; anúncio encerrado ou **esgotado** não recebe pedidos; não dá para pedir **mais do que o disponível**; pedido **nunca é anônimo** (o dono precisa saber para quem vai o item). O pedido só é **concluído com duas confirmações**: o dono marca como entregue e quem pediu confirma o recebimento. Quando todos os itens são entregues, o anúncio fica esgotado e some da busca.

## Requisitos Não Funcionais

| RNF | Descrição | Situação |
|---|---|---|
| RNF01 | Suportar pelo menos 30 usuários simultâneos | 🟡 não medido com teste de carga; a API e o banco ficam em serviços gerenciados da Azure (App Service B1 e PostgreSQL Flexible) |
| RNF02 | Tempo médio de resposta abaixo de 2 s | 🟡 atendido na medição de novembro (média de **179 ms**), mas não na de 03/12/2026: média de **2,62 s** em 137 requisições, com 6 `TimeoutException` (ver [Monitoramento](Monitoramento)) |
| RNF03 | Telas principais em até 3 s na internet móvel | 🟡 não medido em rede móvel; o build de produção do Vite gera arquivos minificados e as listas carregam com esqueleto (*skeleton*) |
| RNF04 / RNF05 | Autenticação por e-mail e senha; senha criptografada | ✅ JWT + BCrypt |
| RNF06 | Funcionalidades privadas só autenticado | ✅ `[Authorize]` na API + `ProtectedRoute` no front |
| RNF07 | LGPD | 🟡 endereço só guardado quando necessário, doação anônima, Política de Privacidade; exclusão de conta ⏳ |
| RNF08 | Disponibilidade | ✅ hospedado na Azure, monitorado pelo Application Insights |
| RNF09 | Recuperação de sessão em falha temporária de conexão | ✅ o JWT (válido por 8 h) fica no `localStorage`: ao recarregar a página ou voltar a conexão, o `AuthContext` restaura a sessão com `GET /users/me`, sem novo login |
| RNF10 / RNF17 | Expansível, código organizado | ✅ camadas + testes |
| RNF11 | Banco suporta crescimento sem mudanças estruturais imediatas | ✅ PostgreSQL relacional com chaves estrangeiras e índices nas consultas mais usadas (e-mail, notificações por usuário); toda mudança de estrutura é versionada por migrations |
| RNF12 / RNF13 / RNF14 | Interface simples, padronizada e responsiva | ✅ Tailwind + componentes reutilizáveis; no celular e no tablet, menu ☰ e telas de login e cadastro adaptadas |
| RNF15 | Poucas etapas para doar ou agendar | ✅ doar (ou pedir um item) é um único formulário, já com a data: o agendamento nasce junto, sem tela extra |
| RNF16 | Android/iOS com Flutter | ➖ projeto reposicionado para Web Apps |
| RNF18 | Serviços em nuvem | ✅ Azure |
| RNF19 | Imagens em serviço externo de mídia, banco guarda só a URL | ✅ Azure Blob Storage (no lugar do Firebase Storage, ver [Decisões Técnicas](Decisoes-Tecnicas)) |

## Trabalho futuro

| Item | Motivo de ter ficado para depois |
|---|---|
| RF22 — Lembretes automáticos | Precisa de uma rotina em segundo plano na API (o tipo de notificação `Lembrete` já existe) |
| RN12 — Denúncias | Precisa de um papel de administrador para moderar |
| Reserva de quantidade nos anúncios | Hoje a quantidade só sai do disponível quando quem pediu confirma o recebimento: pedidos pendentes não reservam o item |
| Mapa embutido das instituições | Hoje o "Ver no mapa" abre o Google Maps. Um mapa com pinos (Leaflet + OpenStreetMap) precisaria guardar latitude/longitude e converter o endereço em coordenadas no cadastro |
| Exclusão de conta (LGPD) | Anonimizar os dados pessoais mantendo o histórico |
