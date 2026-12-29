FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo
COPY src src
RUN dotnet publish src/Quality.Web -c Release -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
# Kalıcı alanlar. Uygulama root olmayan kullanıcıyla çalışır.
RUN mkdir -p uploads /home/app/.aspnet && chown -R $APP_UID uploads /home/app
USER $APP_UID
ENV HOME=/home/app
ENTRYPOINT ["dotnet", "Quality.Web.dll"]
