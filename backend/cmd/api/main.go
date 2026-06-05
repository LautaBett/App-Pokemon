package main

import (
	"context"
	"encoding/json"
	"errors"
	"log"
	"net/http"
	"os"
	"os/signal"
	"strings"
	"syscall"
	"time"

	"pokemon-anil-tracker/backend/internal/config"
	"pokemon-anil-tracker/backend/internal/models"
	"pokemon-anil-tracker/backend/internal/store"
)

type api struct {
	store  *store.MongoStore
	apiKey string
}

func main() {
	cfg := config.Load()

	ctx, stop := signal.NotifyContext(context.Background(), os.Interrupt, syscall.SIGTERM)
	defer stop()

	mongoStore, err := store.NewMongoStore(ctx, cfg.MongoURI, cfg.MongoDatabase)
	if err != nil {
		log.Fatalf("connect mongo: %v", err)
	}
	defer mongoStore.Close(context.Background())

	app := &api{store: mongoStore, apiKey: cfg.APIKey}
	mux := http.NewServeMux()
	mux.HandleFunc("GET /health", app.health)
	mux.HandleFunc("POST /api/progress", app.postProgress)
	mux.HandleFunc("GET /api/groups/{groupId}/progress", app.getGroupProgress)

	server := &http.Server{
		Addr:              ":" + cfg.Port,
		Handler:           app.withMiddleware(mux),
		ReadHeaderTimeout: 5 * time.Second,
	}

	go func() {
		log.Printf("api listening on :%s", cfg.Port)
		if err := server.ListenAndServe(); err != nil && !errors.Is(err, http.ErrServerClosed) {
			log.Fatalf("listen: %v", err)
		}
	}()

	<-ctx.Done()
	shutdownCtx, cancel := context.WithTimeout(context.Background(), 10*time.Second)
	defer cancel()
	_ = server.Shutdown(shutdownCtx)
}

func (a *api) withMiddleware(next http.Handler) http.Handler {
	return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		w.Header().Set("Access-Control-Allow-Origin", "*")
		w.Header().Set("Access-Control-Allow-Headers", "Content-Type, X-API-Key")
		w.Header().Set("Access-Control-Allow-Methods", "GET, POST, OPTIONS")

		if r.Method == http.MethodOptions {
			w.WriteHeader(http.StatusNoContent)
			return
		}

		if a.apiKey != "" && r.Header.Get("X-API-Key") != a.apiKey {
			writeError(w, http.StatusUnauthorized, "invalid api key")
			return
		}

		next.ServeHTTP(w, r)
	})
}

func (a *api) health(w http.ResponseWriter, _ *http.Request) {
	writeJSON(w, http.StatusOK, map[string]string{"status": "ok"})
}

func (a *api) postProgress(w http.ResponseWriter, r *http.Request) {
	var payload models.ProgressPayload
	if err := json.NewDecoder(r.Body).Decode(&payload); err != nil {
		writeError(w, http.StatusBadRequest, "invalid json")
		return
	}

	payload.GroupID = strings.TrimSpace(payload.GroupID)
	payload.PlayerID = strings.TrimSpace(payload.PlayerID)
	payload.DisplayName = strings.TrimSpace(payload.DisplayName)

	if payload.GroupID == "" || payload.PlayerID == "" || payload.DisplayName == "" {
		writeError(w, http.StatusBadRequest, "groupId, playerId and displayName are required")
		return
	}

	now := time.Now().UTC()
	if payload.UpdatedAt.IsZero() {
		payload.UpdatedAt = now
	}
	payload.LastSeenAt = now

	if err := a.store.UpsertProgress(r.Context(), payload); err != nil {
		log.Printf("upsert progress: %v", err)
		writeError(w, http.StatusInternalServerError, "database error")
		return
	}

	w.WriteHeader(http.StatusNoContent)
}

func (a *api) getGroupProgress(w http.ResponseWriter, r *http.Request) {
	groupID := strings.TrimSpace(r.PathValue("groupId"))
	if groupID == "" {
		writeError(w, http.StatusBadRequest, "groupId is required")
		return
	}

	players, err := a.store.GetGroupProgress(r.Context(), groupID)
	if err != nil {
		log.Printf("get group progress: %v", err)
		writeError(w, http.StatusInternalServerError, "database error")
		return
	}

	writeJSON(w, http.StatusOK, models.GroupProgressResponse{
		GroupID: groupID,
		Players: players,
	})
}

func writeJSON(w http.ResponseWriter, status int, value any) {
	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(status)
	_ = json.NewEncoder(w).Encode(value)
}

func writeError(w http.ResponseWriter, status int, message string) {
	writeJSON(w, status, map[string]string{"error": message})
}
