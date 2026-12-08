# Mom Recipes Web

Frontend React com TypeScript, Vite e React Router. O código está organizado por funcionalidades em `src/features`, com as rotas em `src/app` e os componentes e utilitários comuns em `src/shared`.

## Desenvolvimento local

É necessário Node.js 20.19+ ou 22.12+, .NET 8 e PostgreSQL. Na raiz do repositório, configura a ligação e as contas no terminal que vai executar a API:

```powershell
$env:ConnectionStrings__MomRecipes = '<ligação PostgreSQL>'
$env:Accounts__Admin__Password = '<palavra-passe de administração>'
$env:Accounts__User__Password = '<palavra-passe de leitura>'
dotnet tool restore
dotnet tool run dotnet-ef database update --project MomRecipes.Infrastructure --startup-project MomRecipes.WebApi
dotnet run --project MomRecipes.WebApi --launch-profile http
```

Os nomes de utilizador são `admin` e `user` por omissão. Podes alterá-los com `Accounts__Admin__Username` e `Accounts__User__Username`. As palavras-passe devem ter entre 12 e 256 caracteres. Define-as fora do repositório.

Num segundo terminal:

```powershell
cd MomRecipes.Web
npm ci
npm run dev
```

Abre [http://localhost:5173](http://localhost:5173). O Vite encaminha `/api` para `http://localhost:5115`. Usa `API_PROXY_TARGET` no ambiente do Vite se a API usar outro endereço.

## Perfis

- **Admin** cria, edita, elimina e importa receitas, e gere ingredientes.
- **User** consulta e pesquisa o catálogo. As visitas sem sessão também têm acesso de leitura.

O catálogo começa com os dados existentes no PostgreSQL. Para adicionar uma receita por ficheiro, o backoffice aceita um JSON com o mesmo formato que `POST /api/recipes`.

## Build

Executa `npm run build` em `MomRecipes.Web`. Serve o conteúdo de `dist` e a API na mesma origem HTTPS. A API pode servir o frontend se copiares a saída para a pasta `wwwroot` da aplicação publicada. Neste caso, a API também resolve as rotas do React.
