# HelpDesk

Sistema de chamados internos em desenvolvimento, com backend ASP.NET Core, frontend Vue e banco PostgreSQL.

O produto se chama **HelpDesk**.

## Funcionalidades disponíveis

- Autenticação com ASP.NET Core Identity.
- Perfis de administrador principal, administrador de TI e funcionário.
- Criação, listagem e consulta dos detalhes dos chamados.
- Funcionários acessam somente os próprios chamados.
- Administradores acessam todos os chamados.
- Numeração pessoal sequencial por funcionário.
- Identificador geral único para cada chamado.
- Controle de concorrência na geração da numeração.
- Proteção contra CSRF nas operações de alteração.
- Menu lateral recolhível com grupo HelpDesk expansível e acesso a Chamados.
- Cabeçalho e menu em componentes separados, com tema visual centralizado.

A aplicação ainda está em desenvolvimento e não está pronta para implantação em produção.

## Tecnologias

- .NET 10 e ASP.NET Core.
- Entity Framework Core 10.
- PostgreSQL 18 e Npgsql.
- Vue 3, Vue Router e Vite.
- JavaScript.
- ASP.NET Core Identity.

## Estrutura

| Caminho | Finalidade |
|---|---|
| `HelpDask.slnx` | Solução do Visual Studio |
| `HelpDask/` | Backend, API, autenticação e persistência |
| `HelpDask/Migrations/` | Migrations e snapshot do PostgreSQL |
| `HelpDask/MigrationsSqlServer/` | Histórico das migrations antigas, excluído da compilação |
| `helpdask-web/` | Frontend Vue |

As instruções abaixo foram usadas no desenvolvimento com Windows, PowerShell e Visual Studio.

## Pré-requisitos

- SDK do .NET 10.
- Visual Studio com suporte a .NET 10 e desenvolvimento ASP.NET.
- PostgreSQL 18.
- pgAdmin 4.
- Node.js 24 e npm.
- Git.

## 1. Obter o projeto

```powershell
git clone https://github.com/JonatasADavila/HelpDask.git
cd HelpDask
```

Abra `HelpDask.slnx` no Visual Studio.

## 2. Preparar o PostgreSQL

No pgAdmin, conectado como administrador do PostgreSQL:

1. Crie um Login/Group Role chamado `helpdesk_app`.
2. Defina uma senha local forte.
3. Habilite `Can login`.
4. Mantenha desabilitadas as permissões de superusuário, criação de bancos e criação de outros perfis.
5. Crie o banco `helpdesk_dev`, com `helpdesk_app` como proprietário.

Essa configuração permite que o usuário da aplicação administre a estrutura do seu banco de desenvolvimento. As permissões de produção deverão ser definidas na preparação da implantação.

## 3. Configurar os segredos locais

No Visual Studio, clique com o botão direito no projeto C# `HelpDask` e selecione **Manage User Secrets**.

Preencha o arquivo com esta estrutura, substituindo todos os valores entre `<` e `>`:

```json
{
  "ConnectionStrings": {
    "HelpDeskPostgresConnection": "Host=localhost;Port=5432;Database=helpdesk_dev;Username=helpdesk_app;Password=<senha-do-banco>"
  },
  "ContaPrincipal": {
    "NomeCompleto": "Administrador de desenvolvimento",
    "Email": "admin@example.com",
    "Senha": "<senha-da-conta-principal>"
  },
  "ContasTeste": [
    {
      "NomeCompleto": "Funcionario Teste A",
      "Email": "funcionario.teste.a@example.com",
      "Senha": "<senha-do-funcionario-a>"
    },
    {
      "NomeCompleto": "Funcionario Teste B",
      "Email": "funcionario.teste.b@example.com",
      "Senha": "<senha-do-funcionario-b>"
    }
  ]
}
```

Os textos entre `<` e `>` são marcadores, não senhas prontas para uso.

As senhas das contas devem ter pelo menos 12 caracteres, incluindo maiúscula, minúscula, número e símbolo. A senha do banco é independente das senhas das contas.

O arquivo de User Secrets fica fora do repositório. Ele não deve ser enviado ao GitHub, e-mails ou mensagens. User Secrets é uma configuração de desenvolvimento, não um cofre criptografado de produção.

Os inicializadores de desenvolvimento criam os perfis e as contas quando necessário. Alterar uma senha nessa configuração não redefine a senha de uma conta já existente no banco.

### Conta administrativa opcional para testes

Para testar a área administrativa em desenvolvimento, acrescente esta propriedade
na raiz do JSON de User Secrets, antes de `"ContasTeste"`:

```json
"ContaAdministrativaTeste": {
  "NomeCompleto": "Administrador Teste",
  "Email": "admin.teste@example.com",
  "Senha": "<senha-local-forte>"
},
```

Substitua o marcador da senha somente no arquivo local de User Secrets.
Essa configuração cria uma conta com o perfil `AdministradorTI`.
As duas contas de funcionário continuam configuradas em `ContasTeste`.

O inicializador não altera automaticamente os perfis nem a senha de uma conta existente.

## 4. Criar as tabelas

No Visual Studio, abra:

**Tools → NuGet Package Manager → Package Manager Console**

Execute:

```powershell
Update-Database -Context HelpDaskContext -Project HelpDask -StartupProject HelpDask
```

Esse comando aplica as migrations existentes ao PostgreSQL. Não é necessário gerar uma nova migration para instalar o projeto.

As migrations antigas de SQL Server são mantidas como histórico. Elas não são aplicadas ao PostgreSQL e não transferem dados entre os bancos.

## 5. Preparar o certificado local

Em um PowerShell normal, usando a mesma conta do Windows utilizada no desenvolvimento:

```powershell
dotnet dev-certs https --trust

$env:NODE_EXTRA_CA_CERTS = Join-Path $env:TEMP "helpdask-localhost-public.pem"

dotnet dev-certs https --export-path "$env:NODE_EXTRA_CA_CERTS" --format PEM
```

A exportação acima gera o certificado público usado pelo proxy local do Vite.

## 6. Executar o backend

Na raiz do repositório, execute:

```powershell
dotnet run --project .\HelpDask\HelpDask.csproj --launch-profile https
```

O perfil local utiliza:

- HTTPS: `https://localhost:7062`
- HTTP: `http://localhost:5108`

Mantenha essa janela aberta.

A criação automática das contas de desenvolvimento ocorre no ambiente `Development`.

## 7. Executar o frontend

Abra outro PowerShell e entre na pasta `helpdask-web`:

```powershell
cd helpdask-web

npm ci

$env:NODE_EXTRA_CA_CERTS = Join-Path $env:TEMP "helpdask-localhost-public.pem"

npm run dev -- --port 5173 --strictPort
```

A variável de ambiente precisa ser definida na janela que executa o Vite. Se o certificado temporário não existir mais, repita a exportação da etapa anterior.

Acesse:

```text
http://localhost:5173/
```

O Vite encaminha as requisições de `/api` para o backend HTTPS. O C# e o Vue precisam permanecer em execução para o site funcionar.

## Perfis e identificação dos chamados

| Perfil local | Abrir chamados | Consultar chamados |
|---|---|---|
| `AdministradorPrincipal` | Não | Todos os chamados |
| `AdministradorTI` | Sim | Todos os chamados e os próprios em abas separadas |
| `Funcionario` | Sim | Somente os próprios chamados |

A conta principal é dedicada à administração e não pode criar chamados.
Essa restrição é aplicada pela API e pela página Razor, além da interface.

A conta administrativa pode alternar entre “Todos os chamados” e “Meus chamados”.
Na visão geral, aparece o protocolo geral; na pessoal, aparece o número pessoal.
A visão escolhida é preservada ao abrir os detalhes, voltar à lista e atualizar a página.

A numeração pessoal começa em 1 para cada solicitante.

Os endereços dos detalhes usam o identificador geral. Conhecer um endereço não concede acesso: a API verifica as permissões do usuário.

O identificador geral pode ter intervalos. Ele é único, mas não precisa formar uma sequência contínua.

## Verificações de desenvolvimento

Na raiz do repositório, com o backend parado:

```powershell
dotnet build .\HelpDask\HelpDask.csproj
```

Na pasta `helpdask-web`:

```powershell
npm run lint
npm run build
```

O lint pode corrigir arquivos automaticamente; confira o Git após executá-lo.

### Testes manuais realizados com PostgreSQL

- Login e saída das contas.
- Criação, listagem e abertura dos detalhes.
- Numeração pessoal independente por funcionário.
- Bloqueio de acesso a chamados de outro funcionário.
- Consulta geral pela conta principal.
- Dois envios paralelos para a mesma conta, com sucesso e números pessoais distintos e consecutivos.

Essas verificações cobrem os fluxos básicos e um cenário simples de concorrência. Não substituem os testes de carga e de preparação para produção.

## Problemas comuns

| Sintoma | O que conferir |
|---|---|
| Falha ao carregar a configuração | Sintaxe do JSON em User Secrets |
| Conexão não configurada | Chave `ConnectionStrings:HelpDeskPostgresConnection` |
| Falha de autenticação no PostgreSQL | Usuário e senha do banco |
| Erro do proxy ou conexão recusada | Backend em execução na porta configurada |
| Erro de certificado no Vite | Arquivo público e variável `NODE_EXTRA_CA_CERTS` |
| Executável bloqueado durante a build | Pare o backend com `Ctrl+C` antes de compilar |
| HTTP 401 na consulta de sessão antes do login | Ausência de sessão autenticada; a tela deve permitir entrar |

## Próximas etapas

- Separar e aprimorar as áreas de funcionário e administração.
- Criar um layout com menu próprio recolhível e estrutura adaptável à integração.
- Implementar gestão de contas na versão independente.
- Adicionar categorias, setores, impacto, urgência e prioridade.
- Implementar responsáveis, respostas, notas internas e histórico de atendimento.
- Adicionar filtros, paginação, relatórios e metas de atendimento configuráveis.
- Manter a previsão de conclusão opcional.
- Preparar testes adicionais, documentação operacional e backup com restauração.
- Aprimorar a apresentação dos formulários, listas e detalhes dos chamados.

## Integração futura com portal corporativo

A versão independente terá autenticação, navegação e gestão de contas próprias.

Na integração corporativa, o portal será responsável pela identidade, gestão das contas e concessão de acesso. A estrutura visual própria do HelpDesk será adaptada para utilizar o menu e o cabeçalho do portal.

O mecanismo de autenticação e o mapeamento de permissões serão implementados conforme a integração disponível. Essa integração ainda não existe na versão atual.

A gestão de equipamentos e a importação de planilhas ficam previstas para uma etapa posterior à implantação corporativa.