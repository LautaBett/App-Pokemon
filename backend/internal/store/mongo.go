package store

import (
	"context"
	"time"

	"pokemon-anil-tracker/backend/internal/models"

	"go.mongodb.org/mongo-driver/bson"
	"go.mongodb.org/mongo-driver/mongo"
	"go.mongodb.org/mongo-driver/mongo/options"
)

type MongoStore struct {
	client     *mongo.Client
	collection *mongo.Collection
}

func NewMongoStore(ctx context.Context, uri string, database string) (*MongoStore, error) {
	client, err := mongo.Connect(ctx, options.Client().ApplyURI(uri))
	if err != nil {
		return nil, err
	}

	if err := client.Ping(ctx, nil); err != nil {
		_ = client.Disconnect(ctx)
		return nil, err
	}

	collection := client.Database(database).Collection("progress")
	store := &MongoStore{client: client, collection: collection}

	indexCtx, cancel := context.WithTimeout(ctx, 10*time.Second)
	defer cancel()
	if err := store.ensureIndexes(indexCtx); err != nil {
		_ = client.Disconnect(ctx)
		return nil, err
	}

	return store, nil
}

func (s *MongoStore) Close(ctx context.Context) {
	_ = s.client.Disconnect(ctx)
}

func (s *MongoStore) ensureIndexes(ctx context.Context) error {
	_, err := s.collection.Indexes().CreateMany(ctx, []mongo.IndexModel{
		{
			Keys:    bson.D{{Key: "groupId", Value: 1}, {Key: "playerId", Value: 1}},
			Options: options.Index().SetUnique(true),
		},
		{
			Keys: bson.D{{Key: "groupId", Value: 1}, {Key: "lastSeenAt", Value: -1}},
		},
	})
	return err
}

func (s *MongoStore) UpsertProgress(ctx context.Context, payload models.ProgressPayload) error {
	filter := bson.M{
		"groupId":  payload.GroupID,
		"playerId": payload.PlayerID,
	}

	update := bson.M{
		"$set": payload,
	}

	_, err := s.collection.UpdateOne(ctx, filter, update, options.Update().SetUpsert(true))
	return err
}

func (s *MongoStore) GetGroupProgress(ctx context.Context, groupID string) ([]models.ProgressPayload, error) {
	cursor, err := s.collection.Find(
		ctx,
		bson.M{"groupId": groupID},
		options.Find().SetSort(bson.D{{Key: "lastSeenAt", Value: -1}}),
	)
	if err != nil {
		return nil, err
	}
	defer cursor.Close(ctx)

	var players []models.ProgressPayload
	if err := cursor.All(ctx, &players); err != nil {
		return nil, err
	}

	if players == nil {
		return []models.ProgressPayload{}, nil
	}
	return players, nil
}
