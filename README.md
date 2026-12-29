# Azul

Aplicação desktop de gestão de bibliotecas.

## Tecnologias

- C# / WPF (.NET 8)
- MVVM com CommunityToolkit.Mvvm
- PostgreSQL (Neon), via Npgsql
- HandyControl

## Funcionalidades

- **Autenticação** de utilizadores
- **Livros:** listar, pesquisar, adicionar, editar, ativar e desativar
- **Membros:** gestão dos membros da biblioteca
- **Empréstimos:** registar, devolver e anular devoluções
- **Regra dos exemplares:** um livro só fica indisponível quando não há exemplares livres

## Em desenvolvimento

- Cartões de estatísticas
- Painel
- Relatórios
- Definições
- Opções de administrador

## Como executar

1. Clonar o repositório.
2. Abrir a solução no Visual Studio (Windows, com o SDK do .NET 8).
3. Criar uma base de dados PostgreSQL com as tabelas `users`, `books`, `members`, `loans` e `reservations`.
4. Configurar a ligação à base de dados.
5. Compilar e executar.
