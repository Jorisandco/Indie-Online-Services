CREATE TABLE organizations (
	organization_id uuid        NOT NULL DEFAULT uuidv7(),
	name            text        NOT NULL,
	created_at      timestamptz NOT NULL DEFAULT now(),
	updated_at      timestamptz NOT NULL DEFAULT now(),
	deleted_at      timestamptz     NULL,
	CONSTRAINT "PK_organizations_ON_organization_id" PRIMARY KEY (organization_id)
);

CREATE TABLE dev_users (
	dev_user_id   uuid        NOT NULL DEFAULT uuidv7(),
	email         text        NOT NULL,
	password_hash text        NOT NULL,
	created_at    timestamptz NOT NULL DEFAULT now(),
	updated_at    timestamptz NOT NULL DEFAULT now(),
	deleted_at    timestamptz     NULL,
	CONSTRAINT "PK_dev_users_ON_dev_user_id" PRIMARY KEY (dev_user_id)
);

CREATE UNIQUE INDEX "IX_dev_users_ON_email" ON dev_users (lower(email));

CREATE TABLE dev_user_sessions (
	session_id  uuid        NOT NULL DEFAULT uuidv7(),
	dev_user_id uuid        NOT NULL,
	token_hash  bytea       NOT NULL,
	created_at  timestamptz NOT NULL DEFAULT now(),
	expires_at  timestamptz NOT NULL,
	revoked_at  timestamptz     NULL,
	CONSTRAINT "PK_dev_user_sessions_ON_session_id" PRIMARY KEY (session_id),
	CONSTRAINT "FK_dev_user_sessions_ON_dev_user_id" FOREIGN KEY (dev_user_id)
		REFERENCES dev_users (dev_user_id) ON DELETE CASCADE ON UPDATE NO ACTION
);

CREATE UNIQUE INDEX "IX_dev_user_sessions_ON_token_hash"  ON dev_user_sessions (token_hash);
CREATE        INDEX "IX_dev_user_sessions_ON_dev_user_id" ON dev_user_sessions (dev_user_id);

CREATE TABLE organization_members (
	organization_id uuid        NOT NULL,
	dev_user_id     uuid        NOT NULL,
	role            integer     NOT NULL,
	created_at      timestamptz NOT NULL DEFAULT now(),
	CONSTRAINT "PK_organization_members_ON_organization_id_dev_user_id" PRIMARY KEY (organization_id, dev_user_id),
	CONSTRAINT "FK_organization_members_ON_organization_id" FOREIGN KEY (organization_id)
		REFERENCES organizations (organization_id) ON DELETE CASCADE ON UPDATE NO ACTION,
	CONSTRAINT "FK_organization_members_ON_dev_user_id" FOREIGN KEY (dev_user_id)
		REFERENCES dev_users (dev_user_id) ON DELETE CASCADE ON UPDATE NO ACTION
);

CREATE INDEX "IX_organization_members_ON_dev_user_id" ON organization_members (dev_user_id);

CREATE TABLE games (
	game_id         uuid        NOT NULL DEFAULT uuidv7(),
	organization_id uuid        NOT NULL,
	slug            text        NOT NULL,
	name            text        NOT NULL,
	enabled         boolean     NOT NULL DEFAULT true,
	config          jsonb       NOT NULL,
	created_at      timestamptz NOT NULL DEFAULT now(),
	updated_at      timestamptz NOT NULL DEFAULT now(),
	deleted_at      timestamptz     NULL,
	CONSTRAINT "PK_games_ON_game_id" PRIMARY KEY (game_id),
	CONSTRAINT "FK_games_ON_organization_id" FOREIGN KEY (organization_id)
		REFERENCES organizations (organization_id) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE UNIQUE INDEX "IX_games_ON_slug"            ON games (lower(slug));
CREATE        INDEX "IX_games_ON_organization_id" ON games (organization_id);

CREATE TABLE game_users (
	user_id       uuid        NOT NULL DEFAULT uuidv7(),
	game_id       uuid        NOT NULL,
	display_name  text        NOT NULL,
	password_hash text        NOT NULL,
	metadata      jsonb       NOT NULL DEFAULT '{}'::jsonb,
	created_at    timestamptz NOT NULL DEFAULT now(),
	updated_at    timestamptz NOT NULL DEFAULT now(),
	deleted_at    timestamptz     NULL,
	CONSTRAINT "PK_game_users_ON_user_id" PRIMARY KEY (user_id),
	CONSTRAINT "FK_game_users_ON_game_id" FOREIGN KEY (game_id)
		REFERENCES games (game_id) ON DELETE NO ACTION ON UPDATE NO ACTION
);

CREATE UNIQUE INDEX "IX_game_users_ON_game_id_user_id"      ON game_users (game_id, user_id);
CREATE UNIQUE INDEX "IX_game_users_ON_game_id_display_name" ON game_users (game_id, lower(display_name));

CREATE TABLE game_user_sessions (
	session_id uuid        NOT NULL DEFAULT uuidv7(),
	user_id    uuid        NOT NULL,
	token_hash bytea       NOT NULL,
	created_at timestamptz NOT NULL DEFAULT now(),
	expires_at timestamptz NOT NULL,
	revoked_at timestamptz     NULL,
	CONSTRAINT "PK_game_user_sessions_ON_session_id" PRIMARY KEY (session_id),
	CONSTRAINT "FK_game_user_sessions_ON_user_id" FOREIGN KEY (user_id)
		REFERENCES game_users (user_id) ON DELETE CASCADE ON UPDATE NO ACTION
);

CREATE UNIQUE INDEX "IX_game_user_sessions_ON_token_hash" ON game_user_sessions (token_hash);
CREATE        INDEX "IX_game_user_sessions_ON_user_id"    ON game_user_sessions (user_id);

CREATE TABLE friends (
	game_id      uuid        NOT NULL,
	requester_id uuid        NOT NULL,
	addressee_id uuid        NOT NULL,
	status       integer     NOT NULL DEFAULT 0,
	created_at   timestamptz NOT NULL DEFAULT now(),
	CONSTRAINT "PK_friends_ON_requester_id_addressee_id" PRIMARY KEY (requester_id, addressee_id),
	CONSTRAINT "CK_friends_not_self" CHECK (requester_id <> addressee_id),
	CONSTRAINT "FK_friends_ON_requester_id" FOREIGN KEY (game_id, requester_id)
		REFERENCES game_users (game_id, user_id) ON DELETE CASCADE ON UPDATE NO ACTION,
	CONSTRAINT "FK_friends_ON_addressee_id" FOREIGN KEY (game_id, addressee_id)
		REFERENCES game_users (game_id, user_id) ON DELETE CASCADE ON UPDATE NO ACTION
);

CREATE UNIQUE INDEX "IX_friends_ON_friends_pair"        ON friends (least(requester_id, addressee_id), greatest(requester_id, addressee_id));
CREATE        INDEX "IX_friends_ON_addressee_id_status" ON friends (addressee_id, status);

CREATE TABLE blocks (
	game_id    uuid        NOT NULL,
	user_id    uuid        NOT NULL,
	blocked_id uuid        NOT NULL,
	created_at timestamptz NOT NULL DEFAULT now(),
	CONSTRAINT "PK_blocks_ON_user_id_blocked_id" PRIMARY KEY (user_id, blocked_id),
	CONSTRAINT "CK_blocks_not_self" CHECK (user_id <> blocked_id),
	CONSTRAINT "FK_blocks_ON_user_id" FOREIGN KEY (game_id, user_id)
		REFERENCES game_users (game_id, user_id) ON DELETE CASCADE ON UPDATE NO ACTION,
	CONSTRAINT "FK_blocks_ON_blocked_id" FOREIGN KEY (game_id, blocked_id)
		REFERENCES game_users (game_id, user_id) ON DELETE CASCADE ON UPDATE NO ACTION
);

CREATE INDEX "IX_blocks_ON_blocked_id" ON blocks (blocked_id);
