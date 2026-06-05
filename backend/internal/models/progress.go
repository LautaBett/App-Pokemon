package models

import "time"

type ProgressPayload struct {
	GroupID      string    `json:"groupId" bson:"groupId"`
	PlayerID     string    `json:"playerId" bson:"playerId"`
	DisplayName  string    `json:"displayName" bson:"displayName"`
	SaveFileHash string    `json:"saveFileHash" bson:"saveFileHash"`
	UpdatedAt    time.Time `json:"updatedAt" bson:"updatedAt"`
	LastSeenAt   time.Time `json:"lastSeenAt" bson:"lastSeenAt"`
	Game         GameState `json:"game" bson:"game"`
}

type GameState struct {
	Version        string       `json:"version" bson:"version"`
	PlayTimeSecs   int          `json:"playTimeSeconds" bson:"playTimeSeconds"`
	Badges         int          `json:"badges" bson:"badges"`
	PokedexSeen    int          `json:"pokedexSeen" bson:"pokedexSeen"`
	PokedexOwned   int          `json:"pokedexOwned" bson:"pokedexOwned"`
	MapName        string       `json:"mapName" bson:"mapName"`
	Money          int          `json:"money" bson:"money"`
	Party          []PartyEntry `json:"party" bson:"party"`
	ExtractedNotes []string     `json:"extractedNotes,omitempty" bson:"extractedNotes,omitempty"`
}

type PartyEntry struct {
	Species string `json:"species" bson:"species"`
	Level   int    `json:"level" bson:"level"`
	Gender  string `json:"gender" bson:"gender"`
	Shiny   bool   `json:"shiny" bson:"shiny"`
}

type GroupProgressResponse struct {
	GroupID string            `json:"groupId"`
	Players []ProgressPayload `json:"players"`
}
