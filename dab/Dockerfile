FROM mcr.microsoft.com/azure-databases/data-api-builder:2.1.7
COPY dab/dab-config.json /App/dab-config.json
# Not used by DAB. It reads the tables only when it starts, so a new migration must
# change this image: Compose then replaces the container, and DAB sees the new schema.
COPY db/migrations /App/migrations
