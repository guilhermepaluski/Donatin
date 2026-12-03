# Donatin

> Plataforma web que conecta quem quer doar a quem precisa: pessoas e instituições criam campanhas, quem tem itens sobrando publica anúncios, e cada entrega é agendada e confirmada de forma rastreável.

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![React](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-15-4169E1?logo=postgresql&logoColor=white)
![Azure](https://img.shields.io/badge/Azure-App%20Service-0078D4?logo=microsoftazure&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)

Projeto de conclusão de curso (TCC / Portfólio) de Engenharia de Software da **Católica SC**, na linha **Web Apps**.

**Autor:** Guilherme Mafra Paluski

| O quê | Onde |
|---|---|
| Aplicação | https://donatin-d0hsc7hkbvg8eyh7.brazilsouth-01.azurewebsites.net/ |
| API | https://donatin-api-ehdvhbd5gzh8eza5.brazilsouth-01.azurewebsites.net/api |
| Documentação (Wiki) | https://github.com/guilhermepaluski/Donatin/wiki |
| Análise estática | [SonarCloud](https://sonarcloud.io/project/overview?id=guilhermepaluski_Donatin) |

---

## Sobre o projeto

### O problema

Instituições carentes dependem de doações de objetos (cobertores, roupas, itens de higiene, móveis) para cobrir necessidades sazonais. Do outro lado, quem quer doar esbarra em três barreiras: falta de confiança nas instituições, falta de praticidade e falta de informação sobre **onde** e **como** doar. O resultado é a desistência da doação e o descarte de itens perfeitamente utilizáveis.

Uma pesquisa de campo (16 respostas) indicou que 87,5% já tiveram vontade de doar itens físicos e desistiram por não saber onde ou como entregar, e que 100% usariam uma plataforma centralizada para isso.

### A solução

O Donatin centraliza o processo em dois caminhos:

- **Campanhas** — quem precisa publica o que precisa, a meta e o prazo; o doador registra uma **doação** com **agendamento** de entrega ou coleta, e quem recebe **confirma o recebimento**, atualizando o progresso da campanha.
- **Anúncios** — quem tem um item sobrando publica um anúncio; quem precisa **pede o item** e agenda a retirada ou a entrega. O pedido só é concluído com **duas confirmações**: o dono marca como entregue e quem pediu confirma o recebimento.

O agendamento estruturado de entrega/coleta é o diferencial frente aos concorrentes analisados (Givee, Doação do Bem, Solidarizando e Geev), nenhum dos quais oferece logística estruturada de objetos físicos.

### Público-alvo e lançamento

- **Doadores** (pessoas físicas) que querem doar objetos do cotidiano de forma prática.
- **Instituições** (ONGs, igrejas, ações sociais) que querem divulgar necessidades e organizar o recebimento.
- **Estratégia de lançamento:** pré-cadastro manual de 3 a 5 instituições locais e escopo geográfico inicial restrito a Joinville (SC), para resolver o problema do "ovo e da galinha".

---

## Funcionalidades

| Área | O que já funciona |
|---|---|
| Conta | Cadastro (pessoa ou instituição com CNPJ), login com JWT, **recuperação de senha por e-mail**, edição de perfil e foto, perfil público |
| Campanhas | Criar, editar e encerrar; busca paginada por categoria e palavra-chave; imagem de capa; "Ver no mapa" do local de entrega |
| Doações | Doar (entrega ou coleta, anônima ou identificada), editar e cancelar enquanto pendente, confirmação de recebimento pelo dono da campanha |
| Anúncios de itens | Anunciar, editar e encerrar; busca paginada; pedir o item; confirmação em duas etapas (dono e quem pediu) |
| Agendamento | Data sugerida na doação ou no pedido; o receptor pode pedir outra data e o doador reagenda |
| Instituições | Lista com busca por nome, cidade ou bairro e link para o Google Maps |
| Notificações | Sininho com as mudanças de cada doação, pedido e agendamento |
| Impacto | Painel "Seu impacto" e números da plataforma na página inicial |

Requisitos, casos de uso e o que ficou como trabalho futuro estão na [Wiki](https://github.com/guilhermepaluski/Donatin/wiki/Requisitos).

---

## Arquitetura e stack

| Camada | Tecnologia |
|---|---|
| Frontend | React 19 + TypeScript, Vite, Tailwind CSS, React Router, React Hook Form + Zod |
| Backend | ASP.NET Core (.NET 10), Entity Framework Core, Npgsql |
| Banco de dados | PostgreSQL (Azure Database for PostgreSQL – Flexible Server) |
| Autenticação | JWT Bearer, senhas com BCrypt |
| Imagens | Azure Blob Storage (upload pela API) |
| E-mail | SMTP do Gmail (recuperação de senha) |
| Testes | xUnit + Moq + coverlet (back) · Vitest + Testing Library (front) |
| CI/CD | GitHub Actions → Azure App Service |
| Qualidade | SonarCloud |
| Monitoramento | Azure Application Insights |

A API segue uma **arquitetura em camadas** inspirada em Clean Architecture, com **modelo de domínio rico** (validações e transições de estado dentro das entidades):

```mermaid
flowchart LR
    W["Frontend Web<br/>(React)"] -->|HTTP + JWT| A["Donatin.Api<br/>Controllers e DTOs"]
    A --> D["Donatin.Domain<br/>Entidades, regras e interfaces"]
    A --> I["Donatin.Infrastructure<br/>EF Core, repositórios, serviços"]
    I --> D
    I --> P[("PostgreSQL")]
    I --> B[("Azure Blob Storage")]
    I --> G["Gmail (SMTP)"]
```

Diagramas C4, modelo de dados e decisões técnicas: [Arquitetura](https://github.com/guilhermepaluski/Donatin/wiki/Arquitetura) e [Decisões Técnicas](https://github.com/guilhermepaluski/Donatin/wiki/Decisoes-Tecnicas).

---

## Como rodar

### Pré-requisitos

- [Node.js 24](https://nodejs.org/) (front-end)
- [Docker](https://www.docker.com/) com Docker Compose (para o modo Docker)
- [.NET 10 SDK](https://dotnet.microsoft.com/download) e um PostgreSQL 15+ local (apenas para o modo `dotnet run`)

### Arquivos de ambiente (leia antes de rodar)

O projeto usa **dois arquivos `.env` diferentes**, cada um lido por uma parte do sistema. Copiar só um deles não basta:

| Arquivo | Quem lê | Variáveis | Quando é necessário |
|---|---|---|---|
| `.env` na **raiz** | `docker-compose.yml` | `DOCKER_POSTGRES_PASSWORD` | Só ao usar Docker |
| `api/.env` | A API (via DotNetEnv e `env_file` do compose) | `Jwt__Secret`, `ConnectionStrings__DonatinDb` | **Sempre** (Docker ou `dotnet run`) |

Crie os dois a partir dos exemplos versionados:

```bash
cp .env.example .env
cp api/.env.example api/.env
```

**`.env` (raiz)**, usado pelo compose:

```dotenv
DOCKER_POSTGRES_PASSWORD=escolha_uma_senha
```

**`api/.env`**, usado pela aplicação:

```dotenv
Jwt__Secret=uma_chave_aleatoria_com_pelo_menos_32_caracteres
ConnectionStrings__DonatinDb=Host=localhost;Port=5432;Database=donatin_db;Username=SEU_USUARIO;Password=SUA_SENHA
# opcional: upload de imagens
Storage__ConnectionString=cadeia_de_conexao_da_conta_de_armazenamento
# opcional: recuperação de senha (conta do Gmail com "senha de app")
Email__User=conta@gmail.com
Email__Password=senha_de_app_de_16_letras
```

Sem as variáveis opcionais a API sobe normalmente: só o upload de imagens ou o envio do e-mail de recuperação falham.

Observações importantes:

- **No modo Docker**, o compose sobrescreve `ConnectionStrings__DonatinDb` para apontar para o container do banco (`Host=db`). Já o `Jwt__Secret` continua vindo do `api/.env`, por isso esse arquivo é obrigatório nos dois modos.
- **No modo `dotnet run`**, a connection string do `api/.env` é a que vale, então ela deve apontar para o seu PostgreSQL local.
- O `Jwt__Secret` precisa ter **no mínimo 32 caracteres**; a API se recusa a iniciar sem ele. Para gerar um: `openssl rand -base64 48`.
- Escreva comentários em **linha própria**, nunca na mesma linha do valor, pois alguns leitores de `.env` os incluem no valor.
- Os dois `.env` estão no `.gitignore`. Nunca versione segredos; apenas os arquivos `.env.example`.

### Opção A: Docker (recomendado)

Sobe a API e o PostgreSQL juntos:

```bash
docker compose up --build
```

- A API responde na porta publicada em `docker-compose.yml` (`ports` do serviço `api`; por padrão `http://localhost:5080`). A porta 5000 é evitada de propósito, pois o AirPlay Receiver do macOS a ocupa.
- O banco fica exposto em `localhost:5433` para ferramentas externas.
- As **migrations são aplicadas automaticamente** na subida da API.

| Comando | O que faz |
|---|---|
| `docker compose up -d` | Sobe em segundo plano |
| `docker compose logs -f api` | Acompanha os logs da API |
| `docker compose down` | Para tudo, mantendo os dados do banco |
| `docker compose down -v` | Para tudo e **apaga** os dados do banco |

Use `--build` sempre que alterar o código da API.

### Opção B: `dotnet run` (desenvolvimento)

1. Garanta um PostgreSQL rodando e um banco criado, com a connection string correspondente no `api/.env`.
2. Execute:

```bash
cd api/Donatin.Api
dotnet run
```

A porta está definida em `Properties/launchSettings.json`. As migrations também são aplicadas na subida.

> Os dois modos usam **bancos distintos** (o local e o do container), então usuários e campanhas criados em um não aparecem no outro.

### Front-end

```bash
cd web
npm install
npm run dev
```

O front abre em `http://localhost:5173` e chama a API em `http://localhost:5034/api`. Se a API estiver no Docker, rode com `VITE_API_URL=http://localhost:5080/api npm run dev`.

### Testes e cobertura

```bash
dotnet test api/Donatin.sln
```

```bash
cd web && npm run coverage
```

Detalhes da estratégia de testes, do TDD e do SonarCloud: [Qualidade e Testes](https://github.com/guilhermepaluski/Donatin/wiki/Qualidade-e-Testes).

---

## API

A tabela completa de endpoints, com quem pode chamar cada um, está em [Fluxos de Negócio › Tabela de endpoints](https://github.com/guilhermepaluski/Donatin/wiki/Fluxos-de-Negocio#tabela-de-endpoints). Em resumo:

| Recurso | Rotas principais |
|---|---|
| Autenticação | `/api/auth/register`, `/api/auth/login`, `/api/auth/forgot-password`, `/api/auth/reset-password` |
| Usuários e instituições | `/api/users/me`, `/api/users/{id}/public`, `/api/institutions` |
| Campanhas e doações | `/api/campaigns`, `/api/donations` |
| Anúncios e pedidos | `/api/advertisements`, `/api/item-requests` |
| Agendamentos | `/api/schedules` |
| Notificações e impacto | `/api/notifications`, `/api/impact` |
| Imagens | `/api/uploads/image` |

Rotas autenticadas exigem o header `Authorization: Bearer <token>`.

---

## Decisões de projeto

Desvios conscientes em relação ao RFC original (detalhes na [Wiki](https://github.com/guilhermepaluski/Donatin/wiki/Decisoes-Tecnicas)):

- **Web primeiro.** O projeto foi reposicionado da linha Mobile para Web Apps; o Flutter (RNF16) ficou fora do escopo.
- **Dois caminhos.** Campanha + doação (quem precisa pede) e anúncio + pedido (quem tem oferece), reaproveitando agendamento e notificações.
- **Sem distinção de tipo de usuário.** Qualquer usuário autenticado pode criar campanhas (RN02 não implementada).
- **Sem expiração automática em 7 dias (RN06).** Após conversa com o professor, a regra não foi considerada necessária: doações e pedidos pendentes podem ser cancelados pelos envolvidos a qualquer momento.
- **Sem camada de Services.** As regras ficam nas entidades de domínio, e os controllers usam os repositórios diretamente.
- **Imagens no Azure Blob Storage** em vez do Firebase Storage.
- **Enums gravados como texto**, **datas em UTC** e **encerramento por soft delete**, preservando o histórico.

---

## Estrutura do repositório

```
Donatin/
├── api/
│   ├── Donatin.Api/             # Controllers, DTOs, Program.cs
│   ├── Donatin.Domain/          # Entidades, enums, interfaces
│   ├── Donatin.Infrastructure/  # DbContext, migrations, repositórios, serviços (JWT, BCrypt, Blob, e-mail)
│   ├── Donatin.Tests/           # Testes do back-end (xUnit + Moq)
│   ├── Dockerfile
│   └── .env.example
├── web/                         # Front-end React + Vite (páginas, componentes e testes)
├── docs/
│   ├── RFC-Donatin-*.md         # Especificação original
│   └── wiki/                    # Fonte da Wiki do GitHub
├── .github/workflows/           # Deploy da API, deploy do front e SonarCloud
├── docker-compose.yml
└── .env.example
```

---

## Status

| Item | Situação |
|---|---|
| Funcionalidades do RFC | ✅ implementadas, exceto o que está em "Trabalho futuro" |
| Deploy em nuvem pública | ✅ Azure App Service (front e API) + PostgreSQL |
| Testes com TDD e cobertura | ✅ acima da meta (75% back / 25% front) |
| CI/CD | ✅ GitHub Actions, sem deploy manual |
| Análise estática | ✅ SonarCloud com Quality Gate |
| Monitoramento | ✅ Application Insights |
| Documentação | ✅ [Wiki](https://github.com/guilhermepaluski/Donatin/wiki) |

**Trabalho futuro:** lembretes automáticos (RF22), denúncias com moderação (RN12), exclusão de conta com anonimização (LGPD), mapa embutido das instituições e reserva de quantidade nos anúncios. Os motivos estão em [Requisitos › Trabalho futuro](https://github.com/guilhermepaluski/Donatin/wiki/Requisitos#trabalho-futuro).

---

## Contexto acadêmico

Projeto desenvolvido individualmente na disciplina de Portfólio do curso de Engenharia de Software da Católica SC, seguindo as diretrizes do [The Portfolio Playbook](https://github.com/CatolicaSC-Portfolio/The-Portfolio-Playbook). A especificação completa (personas, requisitos, regras de negócio, benchmark e cronograma) está no RFC em [`docs/`](docs/).
