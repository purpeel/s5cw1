package config

import "time"

type Config struct {
	PaymentsURL string         `mapstructure:"payments_url"`
	Postgres    PostgresConfig `mapstructure:"postgres"`
	Booking     PostgresConfig `mapstructure:"booking"`
}

type PostgresConfig struct {
	DSN                string        `mapstructure:"dsn"`
	MaxConns           int           `mapstructure:"max_conns"`
	MaxConnLifetime    time.Duration `mapstructure:"max_conn_lifetime"`
	MaxConnIdteTime    time.Duration `mapstructure:"max_conn_idle_time"`
	HealthcheckTimeout time.Duration `mapstructure:"healthcheck_timeout"`
}
