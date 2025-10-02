To add migration please write
- In Package Console Manager : Add-Migration InitialCreate -Context AppDbContext -Project Library
- In Dotnet CLI : dotnet ef migrations add InitialCreate --context AppDbContext --project Library

To update database please write
- In Package Console Manager : Update-Database -Context AppDbContext -Project Library
- In Dotnet CLI : dotnet ef database update --context AppDbContext --project Library


Techniques used :
- Entity Framework Core
- Serilog : For async logging and tracking every action
- Caching : For a quick response
- Error Handling : Try and Catch blocks
- Health Check : To Ensure the health of each component we depend on
