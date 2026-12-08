# Testes de integração

Os testes fazem pedidos HTTP à API e usam uma base PostgreSQL isolada. A conta de teste precisa da permissão `CREATEDB`. A suite cria uma base com um nome aleatório, aplica as migrações e elimina essa base no fim.

Na raiz da solução, define a ligação à instância de testes e executa:

```powershell
$env:MOM_RECIPES_TEST_POSTGRES = '<connection string do PostgreSQL de testes>'
dotnet test .\MomRecipes.IntegrationTests
```
