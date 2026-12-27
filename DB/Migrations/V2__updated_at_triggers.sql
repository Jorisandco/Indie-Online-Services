CREATE FUNCTION set_updated_at()
RETURNS trigger
LANGUAGE plpgsql
SECURITY INVOKER
SET search_path = ''
AS $$
BEGIN
	NEW.updated_at := now();
	RETURN NEW;
END;
$$;

CREATE TRIGGER "TR_organizations_ON_updated_at"
	BEFORE UPDATE ON organizations
	FOR EACH ROW EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER "TR_dev_users_ON_updated_at"
	BEFORE UPDATE ON dev_users
	FOR EACH ROW EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER "TR_games_ON_updated_at"
	BEFORE UPDATE ON games
	FOR EACH ROW EXECUTE FUNCTION set_updated_at();

CREATE TRIGGER "TR_game_users_ON_updated_at"
	BEFORE UPDATE ON game_users
	FOR EACH ROW EXECUTE FUNCTION set_updated_at();
