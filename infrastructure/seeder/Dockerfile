FROM golang:1.26-alpine AS build
WORKDIR /src
COPY go.mod go.sum ./
RUN go mod download
COPY cmd ./cmd
COPY internal ./internal
RUN CGO_ENABLED=0 go build -o /seed ./cmd/seed

FROM alpine:3.22
WORKDIR /app
COPY --from=build /seed /app/seed
COPY config/compose.yml /app/config/app.yml
USER 65534
ENTRYPOINT ["/app/seed"]
