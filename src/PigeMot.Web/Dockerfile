FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source
COPY Directory.Build.props .
COPY src/PigeMot.Web/PigeMot.Web.csproj src/PigeMot.Web/
RUN dotnet restore src/PigeMot.Web/PigeMot.Web.csproj
COPY tools/wordlist/candidates.csv tools/wordlist/
COPY src/PigeMot.Web/ src/PigeMot.Web/
# The commit, shown after the version. The release workflow gives it, because .git is not copied here.
ARG SOURCE_REVISION=
RUN dotnet publish src/PigeMot.Web/PigeMot.Web.csproj -c Release --no-restore -o /out -p:SourceRevisionId=$SOURCE_REVISION

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /out .
# New named volumes copy this ownership, so the non-root user can write to them.
RUN mkdir -p /data/images /data/keys && chown -R $APP_UID /data
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "PigeMot.Web.dll"]
