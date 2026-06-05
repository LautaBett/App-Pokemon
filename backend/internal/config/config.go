package config

import "os"

type Config struct {
	Port          string
	MongoURI      string
	MongoDatabase string
	APIKey        string
}

func Load() Config {
	return Config{
		Port:          getEnv("PORT", "8080"),
		MongoURI:      getEnv("MONGODB_URI", "mongodb://localhost:27017"),
		MongoDatabase: getEnv("MONGODB_DATABASE", "pokemon_tracker"),
		APIKey:        os.Getenv("API_KEY"),
	}
}

func getEnv(key string, fallback string) string {
	value := os.Getenv(key)
	if value == "" {
		return fallback
	}
	return value
}
