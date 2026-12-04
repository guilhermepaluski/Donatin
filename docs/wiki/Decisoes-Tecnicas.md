# Decisões Técnicas

Cada decisão com o contexto, o que foi escolhido e o custo (trade-off).

## 1. Web primeiro (em vez de app Flutter)
- **Contexto:** o RFC previa um app mobile em Flutter.
- **Decisão:** o projeto foi reposicionado para a linha **Web Apps**: React no front e .NET na API.
- **Trade-off:** perde-se a experiência nativa (RNF16), mas a entrega fica mais segura dentro do prazo e o site funciona em qualquer dispositivo com navegador (layout responsivo). A API é a mesma para um app futuro.

## 2. Dois caminhos: campanha (quem precisa pede) e anúncio (quem tem oferece)
- **Contexto:** o RFC mistura dois modelos: o doador cria uma "postagem com o item que está doando" e quem precisa cria campanhas.
- **Decisão:** existem os dois, cada um com as **suas entidades**: `Campaign` + `Donation` (quem precisa cria a campanha e o doador contribui) e `Advertisement` + `ItemRequest` (quem tem um item anuncia e quem precisa pede).
- **Trade-off:** mais código do que "misturar" tudo numa entidade só com um tipo, mas cada fluxo fica claro e fácil de explicar. Para não duplicar, o anúncio **reaproveita** o que significa a mesma coisa: os enums `ReceiveOption`, `DonationMethod` e `DonationStatus`, os tipos de notificação, o `ResolveMethod` e as tabelas `Schedules` e `Notifications` (ver a decisão 2.1).

## 2.1 Agendamento e notificação compartilhados entre doação e pedido
- **Decisão:** `Schedule` e `Notification` têm `DonationId` **ou** `ItemRequestId` (os dois opcionais). Quem cria escolhe pela fábrica: `new Schedule(donationId, data)` ou `Schedule.ForItemRequest(pedidoId, data)`.
- **Por quê:** as regras de agendamento (RN04, RN05, RN08) ficam escritas uma vez só, em `Schedule`, e recusar/reagendar usa os mesmos endpoints (`POST /schedules` e `POST /schedules/{id}/refuse`). No front, o mesmo `ScheduleCard` aparece no card da doação e no do pedido.
- **Trade-off:** o `SchedulesController` precisa olhar se o agendamento é de uma doação ou de um pedido antes de conferir quem pode agir.

## 3. Qualquer usuário pode criar campanha (RN02 não implementada)
- **Decisão:** não há tipos de usuário com permissões diferentes. Instituição é só um usuário com CNPJ (`User.IsInstitution`).
- **Trade-off:** mais simples e permite pessoas físicas com necessidades reais. Não há verificação de instituições (já era fora do escopo no RFC).

## 4. Autenticação própria com JWT (em vez de Firebase Auth / Auth0)
- **Decisão:** cadastro e login na própria API, senha com **BCrypt** e sessão com **JWT** (expira em 8h), guardado no `localStorage`.
- **Por quê:** sem depender de um provedor de identidade externo, e o controle das regras (e-mail único, CNPJ) fica no back.
- **Trade-off:** a recuperação de senha (RF03) depende de um serviço de e-mail: foi usado o SMTP do Gmail, atrás da interface `IEmailSender` (ver [Fluxos de Negócio](Fluxos-de-Negocio)). `localStorage` é simples, mas exige cuidado com XSS (o React já escapa o conteúdo renderizado).

## 5. Notificações dentro do site (em vez de push com FCM)
- **Decisão:** tabela `Notifications` e o sininho no menu, que consulta a API.
- **Trade-off:** sem push no celular, mas sem serviço externo e com histórico guardado no banco.

## 6. Camadas sem "Services": regras nas entidades (domínio rico)
- **Decisão:** as regras ficam **dentro das entidades** (`Donation.ConfirmDonation()`, `Schedule.RefuseSchedule()`, `Campaign.AddDonation()`), e os controllers orquestram: buscam no repositório, chamam a entidade e salvam.
- **Por quê:** a regra fica num lugar só e é fácil de testar sem banco (testes de domínio).
- **Trade-off:** os controllers têm um pouco mais de código (verificações de permissão e notificações).

## 7. Repositórios com interfaces (inversão de dependência)
- **Decisão:** controllers recebem `ICampaignRepository` etc. por injeção de dependência (`Program.cs`).
- **Por quê:** permite trocar o banco e, principalmente, **testar os controllers com Moq** sem PostgreSQL.

## 8. Encerramento por soft delete
- **Decisão:** `DELETE /campaigns/{id}` marca `IsActive = false` em vez de apagar. As FKs usam `DeleteBehavior.Restrict`.
- **Por quê:** doações e agendamentos antigos continuam com histórico (RN09).

## 9. Enums como texto e datas em UTC
- **Decisão:** enums gravados como `string` no banco e no JSON (`JsonStringEnumConverter`); nomes sem acento (`Concluida`). Datas sempre em UTC na API; o front envia a data escolhida em ISO/UTC (`new Date(...).toISOString()`).
- **Por quê:** banco legível, sem problemas de encoding e sem confusão de fuso horário entre servidor e navegador.

## 10. `PUT` para atualizar campanha
- **Decisão:** atualização completa (`PUT`) em vez de parcial (`PATCH`).
- **Por quê:** o formulário de edição sempre envia todos os campos, e as validações do domínio rodam sobre o objeto inteiro.

## 11. Endereço só quando necessário (LGPD)
- **Decisão:** o endereço de entrega da campanha só é guardado se ela recebe por Entrega, e o endereço do doador só se a doação for por Coleta. Doações por Entrega podem ser anônimas.
- **Por quê:** princípio da minimização de dados da LGPD.

## 12. Azure App Service + GitHub Actions (deploy sem SSH/FTP)
- **Decisão:** front e API em dois App Services, banco em PostgreSQL Flexible Server, deploy automático a cada push na `main` com login por **OIDC** (sem senha guardada no repositório).
- **Por quê:** ambiente público estável, exigido pelo Playbook, e deploy reproduzível. Ver [Deploy](Deploy).

## 13. Migrations aplicadas na subida da API
- **Decisão:** `db.Database.Migrate()` no `Program.cs`.
- **Trade-off:** simplifica o deploy (o banco se atualiza sozinho), mas numa escala maior o ideal seria rodar as migrations como um passo separado do pipeline.

## 14. Imagens no Azure Blob Storage (em vez do Firebase Storage)
- **Contexto:** o RNF19 do RFC previa o Firebase Storage. Desde fevereiro de 2026, o Firebase Storage não funciona no plano gratuito (Spark): é preciso o plano Blaze, com conta de faturamento (cartão).
- **Decisão:** usar o **Azure Blob Storage**, na mesma assinatura e região (Brazil South) da API e do banco, com um contêiner `images` de leitura pública. A API recebe o arquivo, valida e envia ao Blob; o banco guarda só a URL — exatamente a ideia do RNF19.
- **Por quê:** sem cartão (usa os créditos do Azure for Students), custo de centavos por mês, tudo num provedor só e perto da API.
- **Trade-off:** o upload passa pela API (consome banda do App Service) em vez de ir direto do navegador ao Storage. Para o volume do projeto isso não é problema, e permite validar tipo e tamanho no servidor.

## 15. Sem expiração automática em 7 dias (RN06)
- **Contexto:** o RFC previa que uma doação sem confirmação em até 7 dias depois da data agendada fosse marcada como **Expirada** automaticamente.
- **Decisão:** a regra **não foi implementada**. Após conversa com o professor, ela não foi considerada necessária para o projeto.
- **Por quê:** a expiração exigiria uma rotina em segundo plano na API só para mudar um status. Os envolvidos já podem cancelar uma doação ou um pedido pendente a qualquer momento, e a data pode ser recusada e reagendada (RN08).
- **Trade-off:** uma doação esquecida fica **Pendente** até alguém cancelar. O status `Expirada` continua no modelo, pronto para uso se a regra voltar a ser necessária.
